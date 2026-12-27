using Central.Application.Organization.Roles.Repositories;
using Central.Domain.Organization.Roles;
using Central.Infrastructure.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Roles.Repositories;

/// <summary>
/// يفوّض تخزين Role Aggregate للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class RoleRepository(IBaseRepository<Role> repository) : IRoleRepository
{
    public void Add(Role role) => repository.Add(role);
}
