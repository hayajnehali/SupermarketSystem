using System.Linq.Expressions;
using Central.Application.Organization.Roles.Repositories;
using Central.Domain.Organization.Roles;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Roles.Repositories;

/// <summary>
/// يحمّل الدور مع صلاحياته ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class RoleRepository(IBaseRepository<Role> repository) : IRoleRepository
{
    public Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken)
        => FirstAsync(x => x.Id == roleId, cancellationToken);

    public Task<Role?> GetCentralAdminAsync(CancellationToken cancellationToken)
        => FirstAsync(x => x.RoleCode == Role.CentralAdminCode, cancellationToken);

    public void Add(Role role) => repository.Add(role);

    private Task<Role?> FirstAsync(Expression<Func<Role, bool>> predicate, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Permissions).FirstOrDefaultAsync(predicate, cancellationToken);
}
