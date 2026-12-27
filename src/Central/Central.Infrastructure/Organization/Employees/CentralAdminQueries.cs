using Central.Application.Organization.Roles;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Identity;

namespace Central.Infrastructure.Organization.Employees;

/// <summary>
/// التعريف الوحيد لحسابات مدير المركز، وهو الدور الوحيد الذي يعمل دون فرع.
/// </summary>
internal static class CentralAdminQueries
{
    public static IQueryable<Guid> CentralAdminUserIds(this IQueryable<UserRole> userRoles, IQueryable<Role> roles)
        => userRoles
            .Where(x => roles.Any(r => r.Id == x.RoleId && r.IsActive && r.RoleCode == SystemRoles.CentralAdmin))
            .Select(x => x.UserId);
}
