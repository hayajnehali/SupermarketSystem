using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.EmployeeSessions.Errors;
using Branch.Application.Organization.EmployeeSessions.Repositories;
using Branch.Application.Organization.EmployeeSessions.Requests;
using Branch.Application.Organization.OfflineCredentials.Services;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Branch.Domain.Organization.OfflineCredentials;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Security;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.Organization.EmployeeSessions.Services;

/// <summary>
/// يفتح جلسة الموظف في الفرع بعد أن يتحقق المركز من كلمة المرور، ويغلقها ويسجّل نشاطها؛ وعند تعذر الوصول إلى المركز يحوّل الدخول إلى OfflineSignInService (TD-61 وTD-65).
/// </summary>
public sealed class EmployeeSessionService(
    ICentralConnection central,
    IBranchAccessSnapshotRepository snapshots,
    IBranchEmployeeSessionRepository sessions,
    OfflineSignInService offline,
    IBranchUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>The longest life of a session, whatever its activity: one Central check counts for this long (OFF-003).</summary>
    public static readonly TimeSpan AbsoluteLifetime = BranchAccessSnapshot.MaximumOfflineValidity;

    public async Task<Result<Guid>> SignInAsync(
        SignInRequest request, string? deviceCredential, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var missing = FindMissingFields(request);
        if (missing.Length > 0)
            return Result<Guid>.Failure(missing);

        // Checked before the password leaves the branch, so an unknown device cannot use the branch to try passwords.
        if (string.IsNullOrEmpty(deviceCredential)
            || await snapshots.FindActiveDeviceAsync(SecretToken.Hash(deviceCredential), cancellationToken) is not { } deviceId)
            return Result<Guid>.Failure(EmployeeSessionErrors.DeviceNotActive);

        var verified = await central.VerifyEmployeeAsync(
            new EmployeeVerificationRequest(request.UserName, request.Password), cancellationToken);
        if (!verified.IsSuccess)
            // Only a missing answer opens the way without Central. A refusal by Central is final.
            return offline.IsAvailable && verified.Errors is [{ Code: var code }] && code == CentralConnectionErrors.Unavailable.Code
                ? await offline.SignInAsync(request, deviceId, cancellationToken)
                : Result<Guid>.Failure(verified.Errors);

        // Loaded after the answer, because a new snapshot can become active while Central checks the password.
        var employeeId = verified.Data.EmployeeId;
        var snapshot = await snapshots.GetActiveAsync(BranchAccessParts.Employees | BranchAccessParts.Devices, cancellationToken);
        var now = clock.UtcNow.UtcDateTime;
        if (snapshot is null || !snapshot.ContainsActiveEmployeeAndDevice(employeeId, deviceId, now))
            return Result<Guid>.Failure(EmployeeSessionErrors.AccessNotReceived);

        // The clock of the branch can be slightly behind the clock of Central.
        var verifiedAt = verified.Data.VerifiedAtUtc < now ? verified.Data.VerifiedAtUtc : now;
        if (now - verifiedAt > CentralClock.MaxDifference)
            return Result<Guid>.Failure(CentralConnectionErrors.ClockDifference);
        var session = BranchEmployeeSession.Create(
            employeeId, deviceId, snapshot.BranchId, snapshot, now, verifiedAt, verifiedAt + AbsoluteLifetime);
        sessions.Add(session);
        var saved = await unitOfWork.CommitAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<Guid>.Failure(saved.Errors);

        await offline.RememberVerifiedPasswordAsync(request.Password, new OfflineCredentialBinding(
            snapshot.BranchId, employeeId, OfflineCredential.NormalizeUserName(request.UserName),
            verified.Data.VerifiedAtUtc, verifiedAt), cancellationToken);
        return Result<Guid>.Success(session.Id);
    }

    public async Task<Result> SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { IsRevoked: false } session)
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);
        session.Revoke(clock.UtcNow.UtcDateTime, "Signed out.");
        return await unitOfWork.CommitAsync(cancellationToken);
    }

    /// <summary>Extends the idle limit. A failure means that a parallel request or a new snapshot already changed the session.</summary>
    public async Task<Result> RecordActivityAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow.UtcDateTime;
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } session
            || await snapshots.GetActiveAsync(BranchAccessParts.Employees | BranchAccessParts.Devices, cancellationToken) is not { } snapshot
            || !session.IsValidAt(snapshot, now))
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);
        // A parallel request that started later was saved first. Its activity already covers this one.
        if (session.LastActivityAtUtc >= now)
            return Result.Success();
        session.RecordActivity(snapshot, now);
        return await unitOfWork.CommitAsync(cancellationToken);
    }

    private static Error[] FindMissingFields(SignInRequest request)
        => [.. new[] { (request.UserName, nameof(request.UserName)), (request.Password, nameof(request.Password)) }
            .Where(x => string.IsNullOrWhiteSpace(x.Item1))
            .Select(x => Error.Validation(ValidationMessageKeys.Required, "The value is required.", x.Item2))];
}
