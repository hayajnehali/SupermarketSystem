using Central.Application.Organization.Permissions.Repositories;
using Central.Domain.Organization.Permissions;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Permissions.Repositories;

/// <summary>
/// ينفّذ فحوص الصلاحيات اللازمة للكتابة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class PermissionRepository(IBaseRepository<Permission> repository) : IPermissionRepository
{
    public Task<List<Permission>> GetAllAsync(CancellationToken cancellationToken)
        => repository.Query().ToListAsync(cancellationToken);

    public async Task<bool> AreActiveAsync(IReadOnlySet<Guid> permissionIds, CancellationToken cancellationToken)
        => await repository.Query().CountAsync(x => x.IsActive && permissionIds.Contains(x.Id), cancellationToken)
            == permissionIds.Count;

    public void Add(Permission permission) => repository.Add(permission);
}
