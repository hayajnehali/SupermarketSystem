using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.Organization.Employees.Repositories;

/// <summary>
/// يحمّل الموظف للتعديل، وينفّذ فحوص الجلسة وحماية المديرين، ويفوّض التخزين للمستودع العام.
/// </summary>
public sealed class EmployeeRepository(
    IBaseRepository<Employee> repository,
    IBaseRepository<Branch> branches,
    IBaseRepository<UserRole> userRoles,
    IBaseRepository<Role> roles) : IEmployeeRepository
{
    public Task<Employee?> GetByIdAsync(Guid employeeId, CancellationToken cancellationToken)
        => repository.Query()
            .Include(x => x.Assignments)
            .Include(x => x.PermissionGrants)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken);

    public Task<bool> ExistsByNumberAsync(string employeeNumber, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.EmployeeNumber == employeeNumber, cancellationToken);

    public Task<bool> IsCentralAdminAsync(Guid userId, CancellationToken cancellationToken)
        => userRoles.Query().CentralAdminUserIds(roles.Query()).ContainsAsync(userId, cancellationToken);

    public Task<int> CountOtherActiveAdministratorsAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
        return repository.Query().CountAsync(
            x => x.Id != employeeId && x.Status == EmployeeStatus.Active && centralAdmins.Contains(x.UserId),
            cancellationToken);
    }

    public async Task<SignInProfile?> GetSignInProfileAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
        var employee = await repository.Query().AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new { x.Id, x.Status, IsCentralAdmin = centralAdmins.Contains(x.UserId) })
            .FirstOrDefaultAsync(cancellationToken);
        if (employee is null)
            return null;

        var branchIds = await branches.Query().AsNoTracking()
            .AvailableTo(repository.Query(), employee.Id, atUtc)
            .OrderBy(x => x.BranchCode)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        return new SignInProfile(
            employee.Id, employee.Status == EmployeeStatus.Active, employee.IsCentralAdmin, branchIds);
    }

    public Task<bool> CanWorkInBranchAsync(
        Guid employeeId, Guid branchId, DateTime atUtc, CancellationToken cancellationToken)
        => branches.Query().AvailableTo(repository.Query(), employeeId, atUtc)
            .AnyAsync(x => x.Id == branchId, cancellationToken);

    public void Add(Employee employee) => repository.Add(employee);
}
