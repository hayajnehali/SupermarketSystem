using Central.Application.Organization.Employees.Models;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.Repositories;

/// <summary>Persistence contract for the Employee aggregate root.</summary>
public interface IEmployeeRepository
{
    /// <summary>
    /// Loads the tracked employee with the given parts in one query. A part that is not loaded looks empty to Domain,
    /// so the caller names every part that the rule needs.
    /// </summary>
    Task<Employee?> GetByIdAsync(Guid employeeId, EmployeeParts parts, CancellationToken cancellationToken);

    /// <summary>
    /// Checks everything a new employee refers to in one query; null means the role is missing or inactive.
    /// </summary>
    Task<NewEmployeeChecks?> CheckNewEmployeeAsync(
        string employeeNumber, Guid roleId, Guid? branchId, CancellationToken cancellationToken);
    Task<bool> IsCentralAdminAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Active employees, other than this one, who hold the Central Admin role.</summary>
    Task<int> CountOtherActiveAdministratorsAsync(Guid employeeId, CancellationToken cancellationToken);
    Task<SignInProfile?> GetSignInProfileAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);
    Task<bool> CanWorkInBranchAsync(Guid employeeId, Guid branchId, DateTime atUtc, CancellationToken cancellationToken);
    void Add(Employee employee);
}
