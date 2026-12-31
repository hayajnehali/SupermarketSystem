using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.Roles.Errors;
using Central.Application.Organization.Roles.Repositories;
using Supermarket.Application.Shared.Results;
using Central.Domain.Organization.Employees;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Employees.Services;

/// <summary>
/// يمنع أي عملية تترك النظام دون مدير مركزي فعّال (BRS-ORG-020)؛ تستدعيه كل عملية تسحب وصول موظف أو دوره.
/// </summary>
public sealed class AdministratorGuard(IEmployeeRepository employees, IRoleRepository roles, IClock clock)
{
    /// <summary>Succeeds at once for an employee who is not a central administrator. The change is staged only.</summary>
    public async Task<Result> EnsureAnotherAdministratorRemainsAsync(Employee employee, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(employee);
        if (!await employees.IsCentralAdminAsync(employee.UserId, cancellationToken))
            return Result.Success();

        // The role is read before the count: a parallel removal that commits after this read changes the role row,
        // so this save conflicts instead of relying on an old count.
        var role = await roles.GetCentralAdminAsync(cancellationToken)
            ?? throw new InvalidOperationException("The Central Admin role does not exist.");
        var others = await employees.CountOtherActiveAdministratorsAsync(employee.Id, cancellationToken);
        return ApplicationResults.RunDomainAction(RoleErrors.RuleViolation,
            () => role.RegisterAdministratorRemoval(others, clock.UtcNow.UtcDateTime));
    }
}
