using Central.Application.Abstractions;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.DTOs;
using Central.Application.Organization.Employees.Errors;
using Central.Application.Organization.Employees.Models;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.Employees.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Central.Application.Organization.Permissions.Repositories;
using Central.Application.Organization.Roles.Repositories;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Roles;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Employees.Services;

/// <summary>
/// ينسّق دور الموظف وقرارات صلاحياته وإعادة تعيين كلمة سره؛ يسري كل تغيير من أول طلب بعده.
/// </summary>
public sealed class EmployeeAccessService(
    IEmployeeRepository employees,
    IRoleRepository roles,
    IPermissionRepository permissions,
    IEmployeeCredentials credentials,
    AdministratorGuard administrators,
    SessionRevocation sessions,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result> SetRoleAsync(
        Guid employeeId, EmployeeRoleRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await employees.GetByIdAsync(employeeId, EmployeeParts.PermissionGrants, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));
        if (actor.EmployeeId == employeeId)
            return Result.Failure(EmployeeErrors.OwnAccount);
        if (await roles.GetByIdAsync(request.RoleId, cancellationToken) is not { IsActive: true } role)
            return Result.Failure(EmployeeErrors.RoleNotAvailable);

        var now = clock.UtcNow.UtcDateTime;
        var becomesAdministrator = role.RoleCode == Role.CentralAdminCode;
        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () =>
        {
            if (becomesAdministrator)
                employee.BecomeCentralAdministrator(now);
            else
                employee.RecordAccountChange(now);
        });
        if (changed.IsSuccess && !becomesAdministrator)
            changed = await administrators.EnsureAnotherAdministratorRemainsAsync(employee, cancellationToken);
        if (!changed.IsSuccess)
            return changed;

        await credentials.ChangeRoleAsync(employee.UserId, role.Id, cancellationToken);
        return await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<Result> DecidePermissionAsync(
        Guid employeeId, PermissionDecisionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        if (await employees.GetByIdAsync(employeeId, EmployeeParts.PermissionGrants, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));
        if (!await permissions.AreActiveAsync(new HashSet<Guid> { request.PermissionId }, cancellationToken))
            return Result.Failure(EmployeeErrors.PermissionNotAvailable);
        if (request.Effect == EmployeePermissionGrantEffect.Revoke
            && await employees.IsCentralAdminAsync(employee.UserId, cancellationToken))
        {
            return Result.Failure(EmployeeErrors.AdministratorPermissionsFixed);
        }

        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () => employee.DecidePermission(
            request.PermissionId, request.Effect, request.Reason, actor.RequireUserId(), clock.UtcNow.UtcDateTime));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    public async Task<Result> EndPermissionDecisionAsync(
        Guid employeeId, Guid decisionId, CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, EmployeeParts.PermissionGrants, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));

        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation,
            () => employee.EndPermissionDecision(decisionId, clock.UtcNow.UtcDateTime));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    public async Task<Result<TemporaryPasswordResponse>> ResetPasswordAsync(
        Guid employeeId, CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, EmployeeParts.None, cancellationToken) is not { } employee)
            return Result<TemporaryPasswordResponse>.Failure(EmployeeErrors.NotFound(employeeId));
        if (actor.EmployeeId == employeeId)
            return Result<TemporaryPasswordResponse>.Failure(EmployeeErrors.OwnAccount);

        var now = clock.UtcNow.UtcDateTime;
        var allowed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () => employee.RecordAccountChange(now));
        if (!allowed.IsSuccess)
            return Result<TemporaryPasswordResponse>.Failure(allowed.Errors);

        var password = await credentials.ResetPasswordAsync(employee.UserId);
        await sessions.RevokeAllSessionsOfUserAsync(employee.UserId, "Password reset.", now, cancellationToken);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<TemporaryPasswordResponse>.Success(new TemporaryPasswordResponse(password))
            : Result<TemporaryPasswordResponse>.Failure(commit.Errors);
    }

    public async Task<Result> RevokeSessionsAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, EmployeeParts.None, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));

        await sessions.RevokeAllSessionsOfUserAsync(
            employee.UserId, "Revoked by central administration.", clock.UtcNow.UtcDateTime, cancellationToken);
        return await unitOfWork.CommitAsync(cancellationToken);
    }
}
