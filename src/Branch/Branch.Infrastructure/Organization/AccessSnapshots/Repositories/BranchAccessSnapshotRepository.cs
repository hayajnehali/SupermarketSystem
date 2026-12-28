using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.AccessSnapshots.Repositories;

/// <summary>
/// يحمّل نسخة الوصول الفعّالة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchAccessSnapshotRepository(
    IBaseRepository<BranchAccessSnapshot> repository) : IBranchAccessSnapshotRepository
{
    public Task<BranchAccessSnapshot?> GetActiveAsync(CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.IsActive, cancellationToken);

    public void Add(BranchAccessSnapshot snapshot) => repository.Add(snapshot);
}
