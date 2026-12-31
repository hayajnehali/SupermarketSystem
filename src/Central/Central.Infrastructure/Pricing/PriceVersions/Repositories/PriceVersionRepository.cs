using Central.Application.Pricing.PriceVersions.Repositories;
using Central.Domain.Pricing.PriceVersions;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Pricing.PriceVersions.Repositories;

/// <summary>
/// يحمّل قائمة الأسعار للتعديل، ويقرأ الوحدات القابلة للبيع ورقم آخر نشر.
/// </summary>
public sealed class PriceVersionRepository(
    IBaseRepository<PriceVersion> repository, IBaseRepository<Product> products) : IPriceVersionRepository
{
    public Task<PriceVersion?> GetByIdAsync(Guid priceVersionId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(priceVersionId, cancellationToken);

    public Task<PriceVersion?> GetWithPricesAsync(Guid priceVersionId, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Prices).FirstOrDefaultAsync(x => x.Id == priceVersionId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetSellableUnitsAsync(
        IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken)
        => await products.Query().AsNoTracking()
            .Where(x => x.Status != ProductStatus.Inactive)
            .SelectMany(x => x.Units)
            .Where(x => x.IsActive && x.IsSellable && productUnitIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ProductId })
            .ToDictionaryAsync(x => x.Id, x => x.ProductId, cancellationToken);

    public async Task<int> GetLastVersionNumberAsync(CancellationToken cancellationToken)
        => await repository.Query().MaxAsync(x => x.VersionNumber, cancellationToken) ?? 0;

    public void Add(PriceVersion version) => repository.Add(version);
}
