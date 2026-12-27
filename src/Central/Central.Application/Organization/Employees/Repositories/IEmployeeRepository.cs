using Central.Application.Organization.EmployeeSessions.Models;
using Central.Domain.Organization.Employees;

namespace Central.Application.Organization.Employees.Repositories;

/// <summary>Persistence contract for the Employee aggregate root.</summary>
public interface IEmployeeRepository
{
    Task<SignInProfile?> GetSignInProfileAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken);
    Task<bool> CanWorkInBranchAsync(Guid employeeId, Guid branchId, DateTime atUtc, CancellationToken cancellationToken);
    void Add(Employee employee);
}
