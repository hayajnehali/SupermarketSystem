using Central.Application.Organization.Employees.DTOs;
using Central.Application.Organization.Employees.Errors;
using Central.Application.Organization.Employees.Filters;
using Central.Application.Organization.Employees.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Central.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Employees.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة الموظفين مع حساباتهم وأدوارهم بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class EmployeeReadService(
    IBaseRepository<Employee> employees,
    IBaseRepository<Branch> branches,
    IBaseRepository<Permission> permissions,
    IBaseRepository<Role> roles,
    IBaseRepository<UserRole> userRoles,
    UserManager<User> users,
    IClock clock) : IEmployeeReadService
{
    public async Task<Result<PagedResult<EmployeeSummaryResponse>>> SearchAsync(
        EmployeeFilter filter, CancellationToken cancellationToken)
    {
        var atUtc = clock.UtcNow.UtcDateTime;
        var allUsers = users.Users;
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();
        var query = employees.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.RoleId is { } roleId)
            query = query.Where(x => allUserRoles.Any(r => r.UserId == x.UserId && r.RoleId == roleId));
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.Assignments.Any(a => a.BranchId == branchId
                && a.EffectiveFromUtc <= atUtc && (a.EffectiveToUtc == null || a.EffectiveToUtc > atUtc)));
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.EmployeeNumber.Contains(term) || x.FullName.Contains(term)
                || allUsers.Any(u => u.Id == x.UserId && u.UserName!.Contains(term)));

        var page = await query.OrderBy(x => x.EmployeeNumber)
            .Select(x => new EmployeeSummaryResponse(
                x.Id, x.EmployeeNumber, x.FullName,
                allUsers.Where(u => u.Id == x.UserId).Select(u => u.UserName!).First(),
                x.Status,
                allRoles.Where(r => allUserRoles.Any(ur => ur.UserId == x.UserId && ur.RoleId == r.Id))
                    .Select(r => r.RoleCode).FirstOrDefault()))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<EmployeeSummaryResponse>>.Success(page);
    }

    public async Task<Result<EmployeeResponse>> GetAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var allBranches = branches.Query();
        var allPermissions = permissions.Query();
        var allUsers = users.Users;
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();
        var employee = await employees.Query().AsNoTracking()
            .Where(x => x.Id == employeeId)
            .Select(x => new
            {
                x.Id, x.EmployeeNumber, x.FullName, x.Phone, x.Email, x.Status, x.HireDate, x.EndDate,
                Account = allUsers.Where(u => u.Id == x.UserId)
                    .Select(u => new { u.UserName, u.MustChangePassword, u.LockoutEnd })
                    .First(),
                Role = allRoles.Where(r => allUserRoles.Any(ur => ur.UserId == x.UserId && ur.RoleId == r.Id))
                    .Select(r => new { r.Id, r.RoleCode })
                    .FirstOrDefault(),
                Assignments = x.Assignments.OrderBy(a => a.EffectiveFromUtc).ThenBy(a => a.Id)
                    .Join(allBranches, a => a.BranchId, b => b.Id, (a, b) => new BranchAssignmentResponse(
                        a.Id, a.BranchId, b.BranchCode, b.Name, a.EffectiveFromUtc, a.EffectiveToUtc,
                        a.Reason, a.AssignedByUserId))
                    .ToList(),
                Decisions = x.PermissionGrants.OrderBy(g => g.EffectiveFromUtc).ThenBy(g => g.Id)
                    .Join(allPermissions, g => g.PermissionId, p => p.Id, (g, p) => new PermissionDecisionResponse(
                        g.Id, g.PermissionId, p.PermissionCode, g.Effect, g.EffectiveFromUtc, g.EffectiveToUtc,
                        g.Reason, g.GrantedByUserId))
                    .ToList()
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
        if (employee is null)
            return Result<EmployeeResponse>.Failure(EmployeeErrors.NotFound(employeeId));

        return Result<EmployeeResponse>.Success(new EmployeeResponse(
            employee.Id, employee.EmployeeNumber, employee.FullName, employee.Account.UserName!, employee.Phone, employee.Email,
            employee.Status, employee.HireDate, employee.EndDate, employee.Role?.Id, employee.Role?.RoleCode,
            employee.Account.MustChangePassword, employee.Account.LockoutEnd, employee.Assignments, employee.Decisions));
    }
}
