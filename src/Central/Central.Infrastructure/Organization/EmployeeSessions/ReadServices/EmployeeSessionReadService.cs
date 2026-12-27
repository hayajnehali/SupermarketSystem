using Central.Application.Organization.EmployeeSessions.DTOs;
using Central.Application.Organization.EmployeeSessions.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.EmployeeSessions;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Central.Infrastructure.Organization.Employees;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Central.Infrastructure.Organization.EmployeeSessions.ReadServices;

/// <summary>
/// ينفّذ استعلامات الجلسة والصلاحيات الفعلية بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class EmployeeSessionReadService(
    IBaseRepository<EmployeeSession> sessions,
    IBaseRepository<Employee> employees,
    IBaseRepository<Branch> branches,
    IBaseRepository<Role> roles,
    IBaseRepository<UserRole> userRoles,
    IBaseRepository<Permission> permissions) : IEmployeeSessionReadService
{
    public async Task<IReadOnlyList<string>?> GetPermissionsAsync(
        Guid employeeId, Guid? branchId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var allowed = employees.Query().AsNoTracking()
            .Where(x => x.Id == employeeId && x.Status == EmployeeStatus.Active);
        if (branchId is { } activeBranchId)
        {
            var available = branches.Query().AvailableTo(employees.Query(), employeeId, atUtc);
            allowed = allowed.Where(x => available.Any(b => b.Id == activeBranchId));
        }
        else
        {
            var centralAdmins = userRoles.Query().CentralAdminUserIds(roles.Query());
            allowed = allowed.Where(x => centralAdmins.Contains(x.UserId));
        }

        var allPermissions = permissions.Query();
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();

        // One query: no row means no access, while an employee without permissions still returns an empty list.
        return await allowed
            .Select(x => allPermissions
                .Where(p => p.IsActive
                    && !x.PermissionGrants.Any(g => g.PermissionId == p.Id
                        && g.Effect == EmployeePermissionGrantEffect.Revoke
                        && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                    && (x.PermissionGrants.Any(g => g.PermissionId == p.Id
                            && g.Effect == EmployeePermissionGrantEffect.Grant
                            && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                        || allRoles.Any(r => r.IsActive
                            && r.Permissions.Any(rp => rp.PermissionId == p.Id)
                            && allUserRoles.Any(ur => ur.RoleId == r.Id && ur.UserId == x.UserId))))
                .OrderBy(p => p.PermissionCode)
                .Select(p => p.PermissionCode)
                .ToList())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<EmployeeSessionResponse?> GetSessionAsync(
        Guid sessionId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var current = await (
            from session in sessions.Query().AsNoTracking()
            join employee in employees.Query() on session.EmployeeId equals employee.Id
            where session.Id == sessionId
            select new
            {
                session.EmployeeId, employee.EmployeeNumber, employee.FullName, session.ActiveBranchId, session.ExpiresAtUtc
            }).FirstOrDefaultAsync(cancellationToken);
        if (current is null)
            return null;

        var available = await branches.Query().AsNoTracking()
            .AvailableTo(employees.Query(), current.EmployeeId, atUtc)
            .OrderBy(x => x.BranchCode)
            .Select(x => new SessionBranchResponse(x.Id, x.BranchCode, x.Name))
            .ToListAsync(cancellationToken);
        return new EmployeeSessionResponse(current.EmployeeId, current.EmployeeNumber, current.FullName,
            current.ActiveBranchId, DateTime.SpecifyKind(current.ExpiresAtUtc, DateTimeKind.Utc), available, []);
    }
}
