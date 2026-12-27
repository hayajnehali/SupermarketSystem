using Central.Application.Organization.Permissions.Repositories;
using Central.Domain.Organization.Permissions;
using Central.Infrastructure.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Permissions.Repositories;

/// <summary>
/// يفوّض تخزين Permission Aggregate للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class PermissionRepository(IBaseRepository<Permission> repository) : IPermissionRepository
{
    public void Add(Permission permission) => repository.Add(permission);
}
