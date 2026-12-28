using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Repositories;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.Security;
using Central.Application.Results;
using Central.Application.Validation;
using Central.Domain.Organization.EmployeeSessions;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.EmployeeSessions.Services;

/// <summary>
/// ينسّق فتح جلسة الموظف وإغلاقها وتغيير فرعها الفعّال وتسجيل نشاطها.
/// </summary>
public sealed class EmployeeSessionService(
    IEmployeeCredentials credentials,
    IEmployeeRepository employees,
    IEmployeeSessionRepository sessions,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    ISecurityEventLog securityEvents,
    RequestValidator validator)
{
    /// <summary>The longest life of a session, whatever its activity (TD-56).</summary>
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(12);

    public async Task<Result<Guid>> SignInAsync(SignInRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        if (await credentials.VerifyAsync(request.UserName, request.Password) is not { } userId)
        {
            // Stores the failed attempt. A lost race with another attempt still ends as a rejected sign-in.
            // It is never cancelled, or a client could avoid the count by disconnecting.
            await unitOfWork.CommitAsync(CancellationToken.None);
            return Result<Guid>.Failure(EmployeeSessionErrors.InvalidCredentials);
        }

        var now = clock.UtcNow.UtcDateTime;
        var profile = await employees.GetSignInProfileAsync(userId, now, cancellationToken);
        if (profile is not { IsActive: true })
        {
            securityEvents.SignInRejected(userId, "EmployeeNotActive");
            return Result<Guid>.Failure(EmployeeSessionErrors.EmployeeNotActive);
        }

        // Without a requested branch, central administration works in none; everyone else needs one.
        Guid? branchId = request.BranchId ?? (profile.IsCentralAdmin ? null : profile.BranchIds.FirstOrDefault());
        if (branchId is { } chosen && !profile.BranchIds.Contains(chosen))
        {
            securityEvents.SignInRejected(userId, "BranchNotAvailable");
            return Result<Guid>.Failure(EmployeeSessionErrors.BranchNotAvailable);
        }

        var session = EmployeeSession.Issue(profile.EmployeeId, userId, deviceId: null,
            branchId, now, now, now + AbsoluteLifetime);
        sessions.Add(session);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (!commit.IsSuccess)
            return Result<Guid>.Failure(commit.Errors);

        securityEvents.SignedIn(userId, session.Id);
        return Result<Guid>.Success(session.Id);
    }

    public async Task<Result> SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } session)
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);

        var revoked = ApplicationResults.FromDomain(EmployeeSessionErrors.RuleViolation,
            () => session.Revoke(session.IdentityUserId, clock.UtcNow.UtcDateTime, "Signed out."));
        if (!revoked.IsSuccess)
            return revoked;

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (commit.IsSuccess)
            securityEvents.SignedOut(session.IdentityUserId, sessionId);
        return commit;
    }

    /// <summary>Ends any session, for central administration (BRS-ORG-023).</summary>
    public async Task<Result> RevokeAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } session)
            return Result.Failure(EmployeeSessionErrors.NotFound(sessionId));

        var revoked = ApplicationResults.FromDomain(EmployeeSessionErrors.RuleViolation, () => session.Revoke(
            actor.RequireUserId(), clock.UtcNow.UtcDateTime, "Revoked by central administration."));
        return revoked.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : revoked;
    }

    public async Task<Result> ChangeActiveBranchAsync(
        Guid sessionId, ActiveBranchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } session)
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);

        var now = clock.UtcNow.UtcDateTime;
        if (!await employees.CanWorkInBranchAsync(session.EmployeeId, request.BranchId, now, cancellationToken))
            return Result.Failure(EmployeeSessionErrors.BranchNotAvailable);

        var changed = ApplicationResults.FromDomain(EmployeeSessionErrors.RuleViolation,
            () => session.ChangeActiveBranch(request.BranchId, session.IdentityUserId, now));
        if (!changed.IsSuccess)
            return changed;

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (commit.IsSuccess)
            securityEvents.ActiveBranchChanged(sessionId, changed.Data);
        return commit;
    }

    /// <summary>Extends the idle limit. A conflict means that a parallel request already changed the session.</summary>
    public async Task<Result> RecordActivityAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } session)
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);

        var recorded = ApplicationResults.FromDomain(EmployeeSessionErrors.RuleViolation,
            () => session.RecordAuthenticatedActivity(clock.UtcNow.UtcDateTime));
        return recorded.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : recorded;
    }
}
