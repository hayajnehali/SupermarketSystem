using Central.Application.Organization.EmployeeSessions.Models;
using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.Repositories;

/// <summary>Persistence contract for the Employee aggregate root.</summary>
public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid employeeId, CancellationToken cancellationToken);
    Task<bool> ExistsByNumberAsync(string employeeNumber, CancellationToken cancellationToken);
    Task<bool> IsCentralAdminAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Active employees, other than this one, who hold the Central Admin role.</summary>
    Task<int> CountOtherActiveAdministratorsAsync(Guid employeeId, CancellationToken cancellationToken);
    Task<SignInProfile?> GetSignInProfileAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);
    Task<bool> CanWorkInBranchAsync(Guid employeeId, Guid branchId, DateTime atUtc, CancellationToken cancellationToken);
    void Add(Employee employee);
}
