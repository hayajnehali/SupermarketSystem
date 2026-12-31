using Central.Application.Pricing.SellingPrices.DTOs;
using Central.Application.Pricing.SellingPrices.Filters;
using Central.Application.Pricing.SellingPrices.ReadServices;
using Central.Domain.Pricing.PriceVersions;
using Central.Domain.ProductCatalog.Products;
using Central.Infrastructure.Pricing.PriceVersions.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Pricing.SellingPrices.ReadServices;

/// <summary>
/// يقرأ السعر الساري الآن لكل وحدة معروضة للبيع، وسجل الأسعار المنشورة.
/// </summary>
public sealed class SellingPriceReadService(
    IBaseRepository<PriceVersion> versions, IBaseRepository<Product> products, IClock clock) : ISellingPriceReadService
{
    public async Task<Result<PagedResult<SellingPriceResponse>>> SearchAsync(
        SellingPriceFilter filter, CancellationToken cancellationToken)
    {
        var effective = versions.Query().SelectPublishedPrices().EffectiveAt(clock.UtcNow.UtcDateTime);
        var query = products.Query().AsNoTracking()
            .Where(x => x.Status == ProductStatus.Active)
            .SelectMany(x => x.Units, (x, unit) => new { Product = x, Unit = unit })
            .Where(x => x.Unit.IsActive && x.Unit.IsSellable);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.Product.Sku.Contains(term) || x.Product.Name.Arabic.Contains(term) || x.Product.Name.English.Contains(term));
        if (filter.HasPrice is { } hasPrice)
            query = query.Where(x => effective.Any(e => e.ProductId == x.Product.Id && e.ProductUnitId == x.Unit.Id) == hasPrice);

        var page = await query
            .OrderBy(x => x.Product.Sku).ThenBy(x => x.Unit.Code).ThenBy(x => x.Unit.Id)
            .Select(x => new SellingPriceResponse(
                x.Product.Id, x.Product.Sku, x.Product.Name, x.Unit.Id, x.Unit.Code,
                effective.Where(e => e.ProductId == x.Product.Id && e.ProductUnitId == x.Unit.Id).Select(e => (decimal?)e.UnitPrice).FirstOrDefault()))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SellingPriceResponse>>.Success(page);
    }

    public async Task<Result<PagedResult<SellingPriceHistoryResponse>>> SearchHistoryAsync(
        SellingPriceHistoryFilter filter, CancellationToken cancellationToken)
    {
        var query =
            from version in versions.Query().AsNoTracking()
            where version.Status == PriceVersionStatus.Published
            from price in version.Prices
            join product in products.Query() on price.ProductId equals product.Id
            select new { Version = version, Price = price, Product = product };
        if (filter.ProductId is { } productId)
            query = query.Where(x => x.Price.ProductId == productId);
        if (filter.ProductUnitId is { } productUnitId)
            query = query.Where(x => x.Price.ProductUnitId == productUnitId);

        var page = await query
            .OrderByDescending(x => x.Version.EffectiveFromUtc).ThenByDescending(x => x.Version.VersionNumber).ThenBy(x => x.Price.Id)
            .Select(x => new SellingPriceHistoryResponse(
                x.Version.Id, x.Version.VersionNumber!.Value, x.Product.Id, x.Product.Sku, x.Product.Name, x.Price.ProductUnitId,
                x.Product.Units.Where(u => u.Id == x.Price.ProductUnitId).Select(u => u.Code).First(),
                x.Price.UnitPrice, x.Version.EffectiveFromUtc, x.Version.EffectiveToUtc,
                x.Version.ApprovedByUserId!.Value, x.Version.PublishedByUserId!.Value, x.Version.PublishedAtUtc!.Value))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SellingPriceHistoryResponse>>.Success(page);
    }
}
