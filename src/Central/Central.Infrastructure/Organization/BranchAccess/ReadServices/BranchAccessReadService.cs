using Central.Application.Organization.BranchAccess.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.RegisteredDevices;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.BranchAccess.ReadServices;

/// <summary>
/// يجمع محتوى الوصول المنشور لفرع واحد: موظفوه الحاليون وصلاحياتهم في الفرع وأجهزته الفعّالة.
/// </summary>
public sealed class BranchAccessReadService(
    IBaseRepository<Branch> branches,
    IBaseRepository<Employee> employees,
    IBaseRepository<Permission> permissions,
    IBaseRepository<Role> roles,
    IBaseRepository<UserRole> userRoles,
    IBaseRepository<RegisteredDevice> devices,
    UserManager<User> users) : IBranchAccessReadService
{
    private const string BranchPermissionPrefix = "branch.";

    public async Task<BranchAccessContent> GetAccessContentAsync(Guid branchId, DateTime atUtc, CancellationToken cancellationToken)
    {
        var branch = await branches.Query().AsNoTracking()
            .Where(x => x.Id == branchId).Select(x => new { x.BranchCode, x.TimeZoneId }).SingleAsync(cancellationToken);
        var assigned = employees.Query().AsNoTracking()
            .Where(x => x.Status == EmployeeStatus.Active)
            .SelectMany(
                x => x.Assignments.Where(a => a.BranchId == branchId
                    && a.EffectiveFromUtc <= atUtc && (a.EffectiveToUtc == null || a.EffectiveToUtc > atUtc)),
                (x, a) => new { Employee = x, Assignment = a });
        var allRoles = roles.Query();
        var allUserRoles = userRoles.Query();
        var allUsers = users.Users;

        var people = await assigned
            .Select(x => new BranchAccessEmployee(
                x.Employee.Id, x.Employee.EmployeeNumber, x.Employee.FullName, x.Assignment.EffectiveFromUtc,
                allUsers.Where(u => u.Id == x.Employee.UserId).Select(u => u.PasswordChangedAtUtc).FirstOrDefault()))
            .ToListAsync(cancellationToken);
        // A withdrawal wins over the role and over a grant, as it does in Central (TD-56).
        var held = await assigned
            .SelectMany(
                x => permissions.Query().Where(p => p.IsActive && p.PermissionCode.StartsWith(BranchPermissionPrefix)
                    && !x.Employee.PermissionGrants.Any(g => g.PermissionId == p.Id
                        && g.Effect == EmployeePermissionGrantEffect.Revoke
                        && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                    && (x.Employee.PermissionGrants.Any(g => g.PermissionId == p.Id
                            && g.Effect == EmployeePermissionGrantEffect.Grant
                            && g.EffectiveFromUtc <= atUtc && (g.EffectiveToUtc == null || g.EffectiveToUtc > atUtc))
                        || allRoles.Any(r => r.IsActive
                            && r.Permissions.Any(rp => rp.PermissionId == p.Id)
                            && allUserRoles.Any(ur => ur.RoleId == r.Id && ur.UserId == x.Employee.UserId)))),
                (x, p) => new BranchAccessPermission(
                    x.Employee.Id, p.PermissionCode, x.Assignment.EffectiveFromUtc, x.Assignment.EffectiveToUtc))
            .ToListAsync(cancellationToken);
        var active = await devices.Query().AsNoTracking()
            .Where(x => x.BranchId == branchId && x.Status == RegisteredDeviceStatus.Active)
            .Select(x => new BranchAccessDevice(
                x.Id, x.DeviceCode, (byte)x.DeviceType, x.CredentialThumbprint!, x.ActivatedAtUtc!.Value))
            .ToListAsync(cancellationToken);
        return new BranchAccessContent(BranchAccessSerializer.SchemaVersion, branchId, branch.BranchCode, branch.TimeZoneId, people, held, active);
    }
}
