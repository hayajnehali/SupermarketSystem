using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Application.Organization.EmployeeSessions.Repositories;
using Central.Application.Results;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.EmployeeSessions.Services;

/// <summary>
/// يقرأ الجلسة الحالية، ويتحقق مع كل طلب من صلاحيتها ومن حالة الموظف وفرعه وصلاحياته في قاعدة البيانات.
/// </summary>
public sealed class EmployeeSessionReadService(
    IEmployeeSessionRepository sessions, IEmployeeSessionReadService reads, IClock clock)
{
    // Storing activity on every request would write on every read and make parallel requests conflict.
    private static readonly TimeSpan ActivityInterval = TimeSpan.FromMinutes(1);

    public async Task<Result<SessionAccess>> GetAccessAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow.UtcDateTime;
        if (await sessions.GetByIdNoTrackingAsync(sessionId, cancellationToken) is not { } session
            || !ApplicationResults.FromDomain(EmployeeSessionErrors.RuleViolation, () => session.EnsureValidAt(now)).IsSuccess
            || await reads.GetPermissionsAsync(session.EmployeeId, session.ActiveBranchId, now, cancellationToken)
                is not { } permissions)
        {
            return Result<SessionAccess>.Failure(EmployeeSessionErrors.NotSignedIn);
        }

        return Result<SessionAccess>.Success(new SessionAccess(
            session.Id, session.IdentityUserId, session.EmployeeId, session.ActiveBranchId, session.DeviceId,
            permissions, now - session.LastActivityAtUtc >= ActivityInterval));
    }

    /// <summary>The permissions are the ones already verified for this request.</summary>
    public async Task<Result<EmployeeSessionResponse>> GetCurrentAsync(
        Guid sessionId, IReadOnlyList<string> permissions, CancellationToken cancellationToken = default)
        => await reads.GetSessionAsync(sessionId, clock.UtcNow.UtcDateTime, cancellationToken) is { } session
            ? Result<EmployeeSessionResponse>.Success(session with { Permissions = permissions })
            : Result<EmployeeSessionResponse>.Failure(EmployeeSessionErrors.NotSignedIn);
}
