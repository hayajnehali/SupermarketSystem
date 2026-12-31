using Central.Application.Abstractions;
using Central.Application.Organization.Employees.Errors;
using Central.Application.Organization.Employees.Models;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.Employees.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.Employees;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Employees.Services;

/// <summary>
/// ينسّق إيقاف الموظف وإعادته وإنهاء خدمته؛ الإيقاف والإنهاء يلغيان جلساته في الحفظ نفسه (BRS-ORG-009).
/// </summary>
public sealed class EmployeeStatusService(
    IEmployeeRepository employees,
    AdministratorGuard administrators,
    SessionRevocation sessions,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public Task<Result> SuspendAsync(Guid employeeId, CancellationToken cancellationToken = default)
        => ChangeStatusAndRevokeSessionsAsync(employeeId, EmployeeParts.None, (employee, _) => employee.Suspend(), "Employee suspended.", cancellationToken);

    public async Task<Result> EndEmploymentAsync(
        Guid employeeId, EndEmploymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        return validation.IsSuccess
            ? await ChangeStatusAndRevokeSessionsAsync(
                employeeId, EmployeeParts.Assignments | EmployeeParts.PermissionGrants, (employee, now) => employee.EndEmployment(request.EndDate, now),
                "Employment ended.", cancellationToken)
            : validation;
    }

    public async Task<Result> ReactivateAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        if (await employees.GetByIdAsync(employeeId, EmployeeParts.None, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));

        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () => employee.Reactivate());
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private async Task<Result> ChangeStatusAndRevokeSessionsAsync(
        Guid employeeId, EmployeeParts parts, Action<Employee, DateTime> change, string sessionReason,
        CancellationToken cancellationToken)
    {
        if (await employees.GetByIdAsync(employeeId, parts, cancellationToken) is not { } employee)
            return Result.Failure(EmployeeErrors.NotFound(employeeId));
        if (actor.EmployeeId == employeeId)
            return Result.Failure(EmployeeErrors.OwnAccount);

        var now = clock.UtcNow.UtcDateTime;
        var changed = ApplicationResults.RunDomainAction(EmployeeErrors.RuleViolation, () => change(employee, now));
        if (!changed.IsSuccess)
            return changed;
        var released = await administrators.EnsureAnotherAdministratorRemainsAsync(employee, cancellationToken);
        if (!released.IsSuccess)
            return released;

        await sessions.RevokeAllSessionsOfUserAsync(employee.UserId, sessionReason, now, cancellationToken);
        return await unitOfWork.CommitAsync(cancellationToken);
    }
}
