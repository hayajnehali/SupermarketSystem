using Central.Application.Organization.Employees.Models;
using Central.Application.Organization.Employees.Repositories;
using Central.Application.Organization.EmployeeSessions.Models;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Employees.Repositories;

/// <summary>
/// يحمّل الموظف للتعديل، وينفّذ فحوص الجلسة وحماية المديرين، ويفوّض التخزين للمستودع العام.
/// </summary>
public sealed class EmployeeRepository(
    IBaseRepository<Employee> repository,
    IBaseRepository<Branch> branches,
    IBaseRepository<UserRole> userRoles,
    IBaseRepository<Role> roles,
    UserManager<User> users) : IEmployeeRepository
{
    public Task<Employee?> GetByIdAsync(Guid employeeId, EmployeeParts parts, CancellationToken cancellationToken)
    {
        var query = repository.Query();
        if (parts.HasFlag(EmployeeParts.Assignments))
            query = query.Include(x => x.Assignments);
        if (parts.HasFlag(EmployeeParts.PermissionGrants))
            query = query.Include(x => x.PermissionGrants);
        // Both lists of one employee are short, so one joined query costs less than several round trips.
        return query.AsSingleQuery().FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken);
    }

    public Task<NewEmployeeChecks?> CheckNewEmployeeAsync(
        string employeeNumber, Guid roleId, Guid? branchId, CancellationToken cancellationToken)
    {
        var allBranches = branches.Query();
        var allEmployees = repository.Query();
        return roles.Query().AsNoTracking()
            .Where(x => x.Id == roleId && x.IsActive)
            .Select(x => new NewEmployeeChecks(
                x.RoleCode,
                branchId == null || allBranches.Any(b => b.Id == branchId && b.Status == BranchStatus.Active),
                allEmployees.Any(e => e.EmployeeNumber == employeeNumber)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> IsCentralAdminAsync(Guid userId, CancellationToken cancellationToken)
        => userRoles.Query().CentralAdminUserIds(roles.Query()).ContainsAsync(userId, cancellationToken);

    public Task<int> CountOtherActiveAdministratorsAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
        return repository.Query().CountAsync(
            x => x.Id != employeeId && x.Status == EmployeeStatus.Active && centralAdmins.Contains(x.UserId),
            cancellationToken);
    }

    public Task<SignInProfile?> GetSignInProfileAsync(Guid userId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
        var employee = repository.Query().AsNoTracking().Where(x => x.UserId == userId);
        var available = branches.Query().AvailableTo(employee, atUtc);
        var allUsers = users.Users;
        return employee
            .Select(x => new SignInProfile(
                x.Id, x.Status == EmployeeStatus.Active, centralAdmins.Contains(x.UserId),
                allUsers.Any(u => u.Id == x.UserId && u.MustChangePassword),
                available.OrderBy(b => b.BranchCode).Select(b => b.Id).ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> CanWorkInBranchAsync(
        Guid employeeId, Guid branchId, DateTime atUtc, CancellationToken cancellationToken)
        => branches.Query().AvailableTo(repository.Query().Where(x => x.Id == employeeId), atUtc)
            .AnyAsync(x => x.Id == branchId, cancellationToken);

    public void Add(Employee employee) => repository.Add(employee);
}
