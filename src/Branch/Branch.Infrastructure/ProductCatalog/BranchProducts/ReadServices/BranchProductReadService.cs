using Branch.Application.ProductCatalog.BranchProducts.DTOs;
using Branch.Application.ProductCatalog.BranchProducts.Errors;
using Branch.Application.ProductCatalog.BranchProducts.Filters;
using Branch.Application.ProductCatalog.BranchProducts.ReadServices;
using Branch.Domain.Pricing.BranchPriceVersions;
using Branch.Domain.ProductCatalog.BranchProducts;
using Branch.Infrastructure.Pricing.BranchPriceVersions.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.ProductCatalog.BranchProducts.ReadServices;

/// <summary>
/// ينفّذ البحث عن منتجات الفرع وقراءتها بالمعرّف أو الباركود بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class BranchProductReadService(
    IBaseRepository<BranchProduct> products, IBaseRepository<BranchPriceVersion> priceVersions, IClock clock) : IBranchProductReadService
{
    public async Task<Result<PagedResult<BranchProductSummaryResponse>>> SearchAsync(
        BranchProductFilter filter, CancellationToken cancellationToken)
    {
        var query = products.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.Sku.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.Sku).ThenBy(x => x.Id)
            .Select(x => new BranchProductSummaryResponse(x.ProductId, x.Sku, x.Name, x.RequiresExpiryTracking, x.IsActive))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchProductSummaryResponse>>.Success(page);
    }

    public async Task<Result<BranchProductResponse>> GetAsync(Guid productId, CancellationToken cancellationToken)
        => await FindProductResponseAsync(products.Query().Where(x => x.ProductId == productId), cancellationToken) is { } found
            ? Result<BranchProductResponse>.Success(found)
            : Result<BranchProductResponse>.Failure(BranchProductErrors.NotFound(productId));

    public async Task<Result<BranchProductResponse>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken)
    {
        var value = barcode.Trim();
        return await FindProductResponseAsync(
            products.Query().Where(x => x.Barcodes.Any(b => b.IsActive && b.Value == value)), cancellationToken) is { } found
            ? Result<BranchProductResponse>.Success(found)
            : Result<BranchProductResponse>.Failure(BranchProductErrors.ActiveBarcodeNotFound);
    }

    // Split query: one joined query would multiply the rows of the three child collections.
    private Task<BranchProductResponse?> FindProductResponseAsync(IQueryable<BranchProduct> query, CancellationToken cancellationToken)
    {
        var effective = priceVersions.Query().SelectPublishedPrices().EffectiveAt(clock.UtcNow.UtcDateTime);
        return query.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new BranchProductResponse(
                x.ProductId, x.Sku, x.Name, x.RequiresExpiryTracking, x.IsActive,
                x.Units.OrderBy(u => u.Code).ThenBy(u => u.Id)
                    .Select(u => new BranchProductUnitResponse(u.ProductUnitId, u.Code, u.Name, u.IsInventoryBaseUnit,
                        u.IsSellable, u.IsOpenPackAllowed, u.IsWeightBased, u.QuantityPrecision, u.IsActive,
                        effective.Where(e => e.ProductUnitId == u.ProductUnitId).Select(e => (decimal?)e.UnitPrice).FirstOrDefault()))
                    .ToList(),
                x.Barcodes.OrderBy(b => b.Value).ThenBy(b => b.Id)
                    .Select(b => new BranchProductBarcodeResponse(b.Value, b.ProductUnitId, b.IsActive))
                    .ToList(),
                x.UnitConversions.OrderBy(c => c.EffectiveFromUtc).ThenBy(c => c.Id)
                    .Select(c => new BranchProductUnitConversionResponse(
                        c.FromProductUnitId, c.ToProductUnitId, c.ConversionFactor, c.EffectiveFromUtc, c.EffectiveToUtc))
                    .ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }
}
