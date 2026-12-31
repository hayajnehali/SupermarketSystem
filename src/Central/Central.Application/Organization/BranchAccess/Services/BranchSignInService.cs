using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Central.Application.Organization.Security;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.BranchAccess.Services;

/// <summary>
/// يتحقق من كلمة مرور موظف يريد الدخول في الفرع المتصل؛ لا يفتح جلسة في المركز، فالجلسة يفتحها الفرع (TD-61).
/// </summary>
public sealed class BranchSignInService(
    SignInVerification verification,
    ICentralUnitOfWork unitOfWork,
    ISecurityEventLog securityEvents,
    IClock clock,
    ICurrentActor actor)
{
    public async Task<Result<EmployeeVerificationResponse>> VerifyEmployeeAsync(
        EmployeeVerificationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var branchId = actor.RequireBranchId();
        var now = clock.UtcNow.UtcDateTime;
        var verified = await verification.VerifySignInAsync(
            new SignInRequest(request.UserName, request.Password, branchId), now, cancellationToken);
        if (!verified.IsSuccess)
            return Result<EmployeeVerificationResponse>.Failure(verified.Errors);

        // The correct password ends the count of failed attempts, even when it must be replaced first.
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (!commit.IsSuccess)
            return Result<EmployeeVerificationResponse>.Failure(commit.Errors);
        if (verified.Data.MustChangePassword)
            return Result<EmployeeVerificationResponse>.Failure(EmployeeSessionErrors.PasswordChangeRequired);

        securityEvents.VerifiedForBranch(verified.Data.UserId, branchId);
        return Result<EmployeeVerificationResponse>.Success(
            new EmployeeVerificationResponse(verified.Data.EmployeeId, now));
    }
}
