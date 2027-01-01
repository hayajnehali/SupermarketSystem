using Branch.Application.Organization.EmployeeSessions.DTOs;
using Branch.Application.Organization.EmployeeSessions.Errors;
using Branch.Application.Organization.EmployeeSessions.Models;
using Branch.Application.Organization.EmployeeSessions.ReadServices;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Security;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.EmployeeSessions.ReadServices;

/// <summary>
/// يتحقق مع كل طلب من الجلسة والجهاز ونسخة الوصول الفعّالة، ويقرأ الجلسة الحالية، دون تتبّع.
/// </summary>
public sealed class EmployeeSessionReadService(
    IBaseRepository<BranchEmployeeSession> sessions,
    IBaseRepository<BranchAccessSnapshot> snapshots,
    IClock clock) : IEmployeeSessionReadService
{
    // Storing activity on every request would write on every read and make parallel requests conflict.
    private static readonly TimeSpan ActivityInterval = TimeSpan.FromMinutes(1);

    public async Task<Result<SessionAccess>> GetSessionAccessAsync(
        Guid sessionId, string? deviceCredential, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow.UtcDateTime;
        if (string.IsNullOrEmpty(deviceCredential)
            || await sessions.GetByIdNoTrackingAsync(sessionId, cancellationToken) is not { } session
            || await FindSnapshotAsync(session, SecretToken.Hash(deviceCredential), cancellationToken) is not { } snapshot
            || !session.IsValidAt(snapshot, now))
            return Result<SessionAccess>.Failure(EmployeeSessionErrors.NotSignedIn);

        return Result<SessionAccess>.Success(new SessionAccess(
            session.EmployeeId, session.BranchId, session.DeviceId, snapshot.PermissionsOf(session.EmployeeId, now),
            now - session.LastActivityAtUtc >= ActivityInterval));
    }

    /// <summary>
    /// The active snapshot with the rows of this session only. The device row is missing when the credential belongs to
    /// another device, and then the Domain rule rejects the session.
    /// </summary>
    private Task<BranchAccessSnapshot?> FindSnapshotAsync(
        BranchEmployeeSession session, string credentialThumbprint, CancellationToken cancellationToken)
        => snapshots.Query().AsNoTracking()
            .Include(x => x.Employees.Where(e => e.EmployeeId == session.EmployeeId))
            .Include(x => x.Permissions.Where(p => p.EmployeeId == session.EmployeeId))
            .Include(x => x.Devices.Where(d => d.DeviceId == session.DeviceId && d.CredentialThumbprint == credentialThumbprint))
            .AsSingleQuery()
            .FirstOrDefaultAsync(x => x.IsActive, cancellationToken);

    public async Task<Result<EmployeeSessionResponse>> GetCurrentAsync(
        Guid sessionId, IReadOnlyList<string> permissions, CancellationToken cancellationToken)
    {
        var current = await sessions.Query().AsNoTracking()
            .Where(x => x.Id == sessionId)
            .Join(snapshots.Query(), x => x.BranchAccessSnapshotId, s => s.Id, (x, s) => new
            {
                x.EmployeeId, x.BranchId, x.ExpiresAtUtc, x.SignedInOffline,
                Employee = s.Employees.First(e => e.EmployeeId == x.EmployeeId),
                Device = s.Devices.First(d => d.DeviceId == x.DeviceId)
            })
            .Select(x => new EmployeeSessionResponse(
                x.EmployeeId, x.Employee.EmployeeNumber, x.Employee.DisplayName, x.BranchId, x.Device.DeviceCode,
                x.ExpiresAtUtc, x.SignedInOffline, permissions))
            .FirstOrDefaultAsync(cancellationToken);
        return current is null
            ? Result<EmployeeSessionResponse>.Failure(EmployeeSessionErrors.NotSignedIn)
            : Result<EmployeeSessionResponse>.Success(current);
    }
}
