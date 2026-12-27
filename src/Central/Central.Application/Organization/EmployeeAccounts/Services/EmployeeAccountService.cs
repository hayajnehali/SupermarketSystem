using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.EmployeeAccounts.Requests;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Repositories;
using Central.Application.Organization.Security;
using Central.Application.Results;
using Central.Application.Validation;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.EmployeeAccounts.Services;

/// <summary>
/// ينسّق عمليات الموظف على حسابه؛ تغيير كلمة السر يلغي جلساته الأخرى في الحفظ نفسه.
/// </summary>
public sealed class EmployeeAccountService(
    IEmployeeCredentials credentials,
    IEmployeeSessionRepository sessions,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ISecurityEventLog securityEvents,
    RequestValidator validator)
{
    public async Task<Result> ChangePasswordAsync(
        Guid sessionId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } current)
            return Result.Failure(EmployeeSessionErrors.NotSignedIn);

        var userId = current.IdentityUserId;
        var changed = await credentials.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword);
        if (!changed.IsSuccess)
        {
            // A wrong current password counts as a failed attempt, and the count must be stored
            // even when the client disconnects.
            var counted = await unitOfWork.CommitAsync(CancellationToken.None);
            return counted.IsSuccess ? changed : counted;
        }

        var now = clock.UtcNow.UtcDateTime;
        foreach (var other in await sessions.GetOpenByUserAsync(userId, now, cancellationToken))
        {
            if (other.Id != sessionId)
                other.Revoke(userId, now, "Password changed.");
        }

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (commit.IsSuccess)
            securityEvents.PasswordChanged(userId);
        return commit;
    }
}
