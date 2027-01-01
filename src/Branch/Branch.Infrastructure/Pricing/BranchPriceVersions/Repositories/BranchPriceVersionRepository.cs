using Branch.Application.Pricing.BranchPriceVersions.Repositories;
using Branch.Domain.Pricing.BranchPriceVersions;
using Branch.Infrastructure.Pricing.BranchPriceVersions.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence;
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

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetEffectiveUnitPricesAsync(
        IReadOnlyCollection<Guid> productUnitIds, DateTime atUtc, CancellationToken cancellationToken)
    {
        // A unit has a few effective prices at most, and the one that applies comes first.
        var effective = await repository.Query().AsNoTracking().SelectPublishedPrices()
            .Where(x => productUnitIds.Contains(x.ProductUnitId)).EffectiveAt(atUtc)
            .ToListAsync(cancellationToken);
        return effective.GroupBy(x => x.ProductUnitId).ToDictionary(x => x.Key, x => x.First().UnitPrice);
    }

    public void Add(BranchPriceVersion version) => repository.Add(version);
}
