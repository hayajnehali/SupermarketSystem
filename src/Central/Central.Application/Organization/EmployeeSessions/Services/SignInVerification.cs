using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.EmployeeSessions.Errors;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.Security;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.EmployeeSessions.Services;

/// <summary>
/// يتحقق من كلمة المرور وحالة الموظف وفرعه، للدخول في المركز وللدخول في الفرع؛ العملية التي استدعته تحفظ النجاح.
/// </summary>
public sealed class SignInVerification(
    IEmployeeCredentials credentials,
    IEmployeeRepository employees,
    ICentralUnitOfWork unitOfWork,
    ISecurityEventLog securityEvents,
    RequestValidator validator)
{
    public async Task<Result<VerifiedSignIn>> VerifySignInAsync(
        SignInRequest request, DateTime atUtc, CancellationToken cancellationToken)
    {
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<VerifiedSignIn>.Failure(validation.Errors);

        if (await credentials.VerifyPasswordAsync(request.UserName, request.Password) is not { } userId)
        {
            // Stores the failed attempt. A lost race with another attempt still ends as a rejected sign-in.
            // It is never cancelled, or a client could avoid the count by disconnecting.
            await unitOfWork.CommitAsync(CancellationToken.None);
            return Result<VerifiedSignIn>.Failure(EmployeeSessionErrors.InvalidCredentials);
        }

        var profile = await employees.GetSignInProfileAsync(userId, atUtc, cancellationToken);
        if (profile is not { IsActive: true })
        {
            securityEvents.SignInRejected(userId, "EmployeeNotActive");
            return Result<VerifiedSignIn>.Failure(EmployeeSessionErrors.EmployeeNotActive);
        }

        // Without a requested branch, central administration works in none; everyone else needs one.
        Guid? branchId = request.BranchId ?? (profile.IsCentralAdmin ? null : profile.BranchIds.FirstOrDefault());
        if (branchId is { } chosen && !profile.BranchIds.Contains(chosen))
        {
            securityEvents.SignInRejected(userId, "BranchNotAvailable");
            return Result<VerifiedSignIn>.Failure(EmployeeSessionErrors.BranchNotAvailable);
        }

        return Result<VerifiedSignIn>.Success(
            new VerifiedSignIn(userId, profile.EmployeeId, branchId, profile.MustChangePassword));
    }
}
