using Branch.Application.Pricing.BranchPriceVersions.Repositories;
using Branch.Domain.Pricing.BranchPriceVersions;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pricing.BranchPriceVersions.Repositories;

/// <summary>
/// يعرف قوائم الأسعار الموجودة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchPriceVersionRepository(IBaseRepository<BranchPriceVersion> repository) : IBranchPriceVersionRepository
{
    public async Task<IReadOnlyDictionary<Guid, BranchPriceVersion>> GetByPriceVersionIdsAsync(
        IReadOnlyCollection<Guid> priceVersionIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => priceVersionIds.Contains(x.PriceVersionId))
            .ToDictionaryAsync(x => x.PriceVersionId, cancellationToken);

    public void Add(BranchPriceVersion version) => repository.Add(version);
}
