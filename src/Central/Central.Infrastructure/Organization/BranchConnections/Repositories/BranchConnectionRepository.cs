using Central.Application.Organization.BranchConnections.Repositories;
using Central.Domain.Organization.BranchConnections;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.BranchConnections.Repositories;

/// <summary>
/// يحمّل اتصال الفرع مع مفاتيحه أو بدونها، ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchConnectionRepository(IBaseRepository<BranchConnection> repository) : IBranchConnectionRepository
{
    public Task<BranchConnection?> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);

    public Task<BranchConnection?> GetWithKeysAsync(Guid branchId, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Keys).FirstOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);

    public void Add(BranchConnection connection) => repository.Add(connection);
}
