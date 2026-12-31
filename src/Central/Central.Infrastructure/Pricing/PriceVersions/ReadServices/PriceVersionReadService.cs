using Central.Application.Pricing.PriceVersions.DTOs;
using Central.Application.Pricing.PriceVersions.Errors;
using Central.Application.Pricing.PriceVersions.Filters;
using Central.Application.Pricing.PriceVersions.ReadServices;
using Central.Domain.Pricing.PriceVersions;
using Central.Domain.ProductCatalog.Products;
using Central.Infrastructure.Pricing.PriceVersions.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Pricing.PriceVersions.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة قوائم الأسعار بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class PriceVersionReadService(
    IBaseRepository<PriceVersion> versions, IBaseRepository<Product> products, IClock clock) : IPriceVersionReadService
{
    public async Task<Result<PagedResult<PriceVersionSummaryResponse>>> SearchAsync(
        PriceVersionFilter filter, CancellationToken cancellationToken)
    {
        var query = versions.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.ProductId is { } productId)
            query = query.Where(x => x.Prices.Any(p => p.ProductId == productId));

        var page = await query
            .OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Select(x => new PriceVersionSummaryResponse(
                x.Id, x.VersionNumber, x.Status, x.CurrencyCode, x.EffectiveFromUtc, x.EffectiveToUtc, x.Prices.Count,
                x.CreatedAtUtc, x.PublishedAtUtc))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<PriceVersionSummaryResponse>>.Success(page);
    }

    public async Task<Result<PriceVersionResponse>> GetAsync(Guid priceVersionId, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var effective = versions.Query().SelectPublishedPrices().EffectiveAt(clock.UtcNow.UtcDateTime);
        return await versions.Query().AsNoTracking()
            .Where(x => x.Id == priceVersionId)
            .Select(x => new PriceVersionResponse(
                x.Id, x.VersionNumber, x.Status, x.CurrencyCode, x.EffectiveFromUtc, x.EffectiveToUtc,
                x.CreatedByUserId, x.CreatedAtUtc, x.ApprovedByUserId, x.ApprovedAtUtc, x.PublishedByUserId, x.PublishedAtUtc,
                x.Prices
                    .Join(allProducts, p => p.ProductId, product => product.Id, (p, product) => new { Price = p, Product = product })
                    .OrderBy(p => p.Product.Sku).ThenBy(p => p.Price.Id)
                    .Select(p => new ProductPriceResponse(
                        p.Product.Id, p.Product.Sku, p.Product.Name, p.Price.ProductUnitId,
                        p.Product.Units.Where(u => u.Id == p.Price.ProductUnitId).Select(u => u.Code).First(),
                        p.Price.UnitPrice,
                        effective.Where(e => e.ProductId == p.Price.ProductId && e.ProductUnitId == p.Price.ProductUnitId).Select(e => (decimal?)e.UnitPrice).FirstOrDefault()))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<PriceVersionResponse>.Success(found)
            : Result<PriceVersionResponse>.Failure(PriceVersionErrors.NotFound(priceVersionId));
    }
}
