using Central.Application.Abstractions;
using Central.Application.Organization.Branches.Repositories;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Employees.DTOs;
using Central.Application.Organization.Employees.Errors;
using Central.Application.Organization.Employees.Models;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.Employees.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Roles;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Employees.Services;

/// <summary>
/// ينسّق إنشاء الموظف مع حسابه ودوره وفرعه في حفظ واحد، وتعديل بياناته وتعييناته على الفروع.
/// </summary>
public sealed class EmployeeService(
    IEmployeeRepository employees,
    IBranchRepository branches,
    IEmployeeCredentials credentials,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<EmployeeAccountCreatedResponse>> CreateAsync(
        CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return CreationFailed(validation.Errors);

        var checks = await employees.CheckNewEmployeeAsync(
            request.EmployeeNumber, request.RoleId, request.BranchId, cancellationToken);
        if (checks is null)
            return CreationFailed([EmployeeErrors.RoleNotAvailable]);
        if (request.BranchId is null && checks.RoleCode != Role.CentralAdminCode)
            return CreationFailed([EmployeeErrors.BranchRequired]);
        if (!checks.BranchIsAvailable)
            return CreationFailed([EmployeeErrors.BranchNotAvailable]);
        if (checks.NumberExists)
            return CreationFailed([EmployeeErrors.NumberInUse(request.EmployeeNumber)]);

        var account = await credentials.CreateAccountWithTemporaryPasswordAsync(request.UserName);
        if (!account.IsSuccess)
            return CreationFailed(account.Errors);

        var now = clock.UtcNow.UtcDateTime;
        var created = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () =>
        {
            var employee = Employee.Create(account.Data.UserId, request.EmployeeNumber, request.FullName,
                request.HireDate, request.Phone, request.Email);
            if (request.BranchId is { } firstBranchId)
                employee.AssignToBranch(firstBranchId, now, actor.RequireUserId(), now);
            return employee;
        });
        if (!created.IsSuccess)
            return CreationFailed(created.Errors);

        employees.Add(created.Data);
        credentials.AssignRole(account.Data.UserId, request.RoleId);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<EmployeeAccountCreatedResponse>.Success(new EmployeeAccountCreatedResponse(
                created.Data.Id, request.UserName, account.Data.Password))
            : CreationFailed(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await LoadChangeAndSaveAsync(employeeId, EmployeeParts.None,
                employee => employee.UpdateProfile(request.FullName, request.Phone, request.Email), cancellationToken)
            : validation;
    }

    public Task<Result> AssignToBranchAsync(
        Guid employeeId, BranchAssignmentRequest request, CancellationToken cancellationToken = default)
        => ValidateAndChangeBranchAsync(employeeId, request, (employee, fromUtc, actorId, now) =>
            employee.AssignToBranch(request.BranchId, fromUtc, actorId, now, request.Reason), cancellationToken);

    public Task<Result> TransferAsync(
        Guid employeeId, Guid assignmentId, BranchAssignmentRequest request, CancellationToken cancellationToken = default)
        => ValidateAndChangeBranchAsync(employeeId, request, (employee, fromUtc, actorId, now) =>
            employee.TransferToBranch(assignmentId, request.BranchId, fromUtc, actorId, now, request.Reason), cancellationToken);

    public async Task<Result> EndAssignmentAsync(
        Guid employeeId, Guid assignmentId, EndAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = clock.UtcNow.UtcDateTime;
        if (request.EffectiveToUtc < now)
            return Result.Failure(EmployeeErrors.EffectiveInPast with { Field = nameof(request.EffectiveToUtc) });
        return await LoadChangeAndSaveAsync(employeeId, EmployeeParts.Assignments,
            employee => employee.EndBranchAssignment(assignmentId, request.EffectiveToUtc ?? now, now), cancellationToken);
    }

    private async Task<Result> ValidateAndChangeBranchAsync(
        Guid employeeId, BranchAssignmentRequest request, Action<Employee, DateTime, Guid, DateTime> change,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;

        var now = clock.UtcNow.UtcDateTime;
        if (request.EffectiveFromUtc < now)
            return Result.Failure(EmployeeErrors.EffectiveInPast);
        if (!await branches.IsActiveByIdAsync(request.BranchId, cancellationToken))
            return Result.Failure(EmployeeErrors.BranchNotAvailable);

        return await LoadChangeAndSaveAsync(employeeId, EmployeeParts.Assignments,
            employee => change(employee, request.EffectiveFromUtc ?? now, actor.RequireUserId(), now), cancellationToken);
    }

    private async Task<Result> LoadChangeAndSaveAsync(
        Guid employeeId, EmployeeParts parts, Action<Employee> change, CancellationToken cancellationToken)
    {
        if (await employees.GetByIdAsync(employeeId, parts, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));

        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () => change(employee));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private static Result<EmployeeAccountCreatedResponse> CreationFailed(IReadOnlyList<Error> errors)
        => Result<EmployeeAccountCreatedResponse>.Failure(errors);
}
