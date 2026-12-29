using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.ProductCatalog.BranchProducts.Repositories;

/// <summary>
/// يحمّل منتجات الصفحة دفعة واحدة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchProductRepository(IBaseRepository<BranchProduct> repository) : IBranchProductRepository
{
    // Split query: one joined query would multiply the rows of the three child collections.
    public async Task<IReadOnlyDictionary<Guid, BranchProduct>> GetByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Include(x => x.Units).Include(x => x.Barcodes).Include(x => x.UnitConversions)
            .Where(x => productIds.Contains(x.ProductId))
            .AsSplitQuery()
            .ToDictionaryAsync(x => x.ProductId, cancellationToken);

    public void Add(BranchProduct product) => repository.Add(product);
}
