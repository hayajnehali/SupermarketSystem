using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.BranchClocks.Repositories;
using Branch.Application.Organization.EmployeeSessions.Errors;
using Branch.Application.Organization.EmployeeSessions.Repositories;
using Branch.Application.Organization.EmployeeSessions.Requests;
using Branch.Application.Organization.OfflineCredentials.Repositories;
using Branch.Application.Organization.OfflineCredentials.Verification;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Branch.Domain.Organization.BranchEmployeeSessions;
using Branch.Domain.Organization.OfflineCredentials;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Organization.OfflineCredentials.Services;

/// <summary>
/// يحفظ بيانات فحص محمية بعد كل دخول يقبله المركز، ويفتح بها جلسة عندما لا يمكن الوصول إلى المركز (TD-65).
/// </summary>
public sealed class OfflineSignInService(
    IOfflineCredentialRepository credentials,
    IBranchClockRepository clocks,
    IBranchAccessSnapshotRepository snapshots,
    IBranchEmployeeSessionRepository sessions,
    IOfflinePasswordVerifier verifier,
    IBranchUnitOfWork unitOfWork,
    IClock clock)
{
    public bool IsAvailable => verifier.IsAvailable;

    /// <summary>
    /// Stores the data for a later offline sign-in. The employee is already signed in, so a failure changes nothing now:
    /// a conflict only means that a parallel sign-in stored it first.
    /// </summary>
    public async Task RememberVerifiedPasswordAsync(
        string password, OfflineCredentialBinding binding, CancellationToken cancellationToken)
    {
        if (!verifier.IsAvailable || verifier.Protect(password, binding) is not { } protectedVerifier)
            return;
        if (await credentials.GetByEmployeeAsync(binding.EmployeeId, cancellationToken) is { } known)
            known.Renew(binding, protectedVerifier);
        else
            credentials.Add(OfflineCredential.Create(binding, protectedVerifier));
        await unitOfWork.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Every refusal that depends on the employee looks the same and takes the same time. Two saves are needed: the
    /// attempt is counted before the password is checked, so that parallel attempts cannot escape the count.
    /// </summary>
    public async Task<Result<Guid>> SignInAsync(SignInRequest request, Guid deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = clock.UtcNow.UtcDateTime;
        if (await snapshots.GetActiveAsync(BranchAccessParts.Employees | BranchAccessParts.Devices, cancellationToken) is not { } snapshot)
            return Result<Guid>.Failure(EmployeeSessionErrors.AccessNotReceived);
        if (await clocks.GetAsync(snapshot.BranchId, cancellationToken) is not { } branchClock || !branchClock.IsTrustedAt(now))
            return Result<Guid>.Failure(EmployeeSessionErrors.ClockNotTrusted);

        var credential = await credentials.GetLatestByUserNameAsync(
            OfflineCredential.NormalizeUserName(request.UserName), cancellationToken);
        if (credential is null || !CanSignIn(credential, snapshot, deviceId, now))
        {
            verifier.CheckNobody(request.Password);
            return Result<Guid>.Failure(EmployeeSessionErrors.OfflineSignInRefused);
        }

        credential.CountAttempt(now);
        var counted = await unitOfWork.CommitAsync(cancellationToken);
        if (!counted.IsSuccess)
            return Result<Guid>.Failure(counted.Errors);
        if (verifier.Check(request.Password, credential.ProtectedVerifier, credential.Binding) != OfflinePasswordCheck.Matches)
            return Result<Guid>.Failure(EmployeeSessionErrors.OfflineSignInRefused);

        credential.ClearAttempts();
        // The limits count from the check by Central and not from now, so an offline sign-in never extends them.
        var session = BranchEmployeeSession.Create(credential.EmployeeId, deviceId, snapshot.BranchId, snapshot, now,
            credential.VerifiedAtUtc, credential.VerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity, signedInOffline: true);
        sessions.Add(session);
        var saved = await unitOfWork.CommitAsync(cancellationToken);
        return saved.IsSuccess ? Result<Guid>.Success(session.Id) : Result<Guid>.Failure(saved.Errors);
    }

    private static bool CanSignIn(OfflineCredential credential, BranchAccessSnapshot snapshot, Guid deviceId, DateTime atUtc)
        => credential.BranchId == snapshot.BranchId
            && !credential.IsLockedAt(atUtc)
            && credential.IsUsableAt(atUtc, snapshot.PasswordChangedAtUtcOf(credential.EmployeeId))
            && snapshot.ContainsActiveEmployeeAndDevice(credential.EmployeeId, deviceId, atUtc);
}
