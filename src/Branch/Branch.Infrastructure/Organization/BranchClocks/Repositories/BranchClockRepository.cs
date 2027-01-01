using Branch.Application.Organization.BranchClocks.Repositories;
using Branch.Domain.Organization.BranchClocks;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Organization.BranchClocks.Repositories;

/// <summary>
/// يحمّل سجل وقت الفرع ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchClockRepository(IBaseRepository<BranchClock> repository) : IBranchClockRepository
{
    public Task<BranchClock?> GetAsync(Guid branchId, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);

    public void Add(BranchClock clock) => repository.Add(clock);
}
