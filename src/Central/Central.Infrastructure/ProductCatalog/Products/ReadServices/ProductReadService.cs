using Central.Application.ProductCatalog.Products.DTOs;
using Central.Application.ProductCatalog.Products.Errors;
using Central.Application.ProductCatalog.Products.Filters;
using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Domain.ProductCatalog.Products;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.Products.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة المنتجات بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class ProductReadService(IBaseRepository<Product> products) : IProductReadService
{
    private static readonly Expression<Func<Product, ProductResponse>> ToProduct = x =>
        new ProductResponse(
            x.Id,
            x.Sku,
            x.Name,
            x.Description,
            x.CategoryId,
            x.BrandId,
            x.CountryOfOriginId,
            x.RequiresExpiryTracking,
            x.Status,
            x.Units.OrderBy(u => u.Code).ThenBy(u => u.Id)
                .Select(u => new ProductUnitResponse(u.Id, u.Code, u.Name, u.Kind, u.IsInventoryBaseUnit,
                    u.IsSellable, u.IsOpenPackAllowed, u.IsWeightBased, u.QuantityPrecision, u.IsActive))
                .ToList(),
            x.Barcodes.OrderBy(b => b.Value).ThenBy(b => b.Id)
                .Select(b => new ProductBarcodeResponse(b.Id, b.Value, b.Type, b.ProductUnitId, b.IsPrimary, b.IsActive))
                .ToList(),
            x.UnitConversions.OrderBy(c => c.EffectiveFromUtc).ThenBy(c => c.Id)
                .Select(c => new ProductUnitConversionResponse(c.Id, c.FromProductUnitId, c.ToProductUnitId,
                    c.ConversionFactor, c.EffectiveFromUtc, c.EffectiveToUtc, c.IsActive))
                .ToList(),
            x.Components.OrderBy(c => c.EffectiveFromUtc).ThenBy(c => c.Id)
                .Select(c => new ProductComponentResponse(c.Id, c.ComponentProductId, c.ComponentProductUnitId,
                    c.ComponentQuantity, c.EffectiveFromUtc, c.EffectiveToUtc, c.IsActive))
                .ToList());

    public async Task<Result<PagedResult<ProductSummaryResponse>>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken)
    {
        var query = products.Query().AsNoTracking();
        if (filter.CategoryId is { } categoryId)
            query = query.Where(x => x.CategoryId == categoryId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.Sku.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.Sku)
            .Select(x => new ProductSummaryResponse(x.Id, x.Sku, x.Name, x.CategoryId, x.BrandId, x.Status))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<ProductSummaryResponse>>.Success(page);
    }

    public async Task<Result<ProductResponse>> GetAsync(Guid productId, CancellationToken cancellationToken)
        => await FirstProductAsync(products.Query().Where(x => x.Id == productId), cancellationToken) is { } found
            ? Result<ProductResponse>.Success(found)
            : Result<ProductResponse>.Failure(ProductErrors.NotFound(productId));

    public async Task<Result<ProductResponse>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken)
    {
        var value = barcode.Trim();
        return await FirstProductAsync(
            products.Query().Where(x => x.Barcodes.Any(b => b.IsActive && b.Value == value)), cancellationToken) is { } found
            ? Result<ProductResponse>.Success(found)
            : Result<ProductResponse>.Failure(ProductErrors.ActiveBarcodeNotFound);
    }

    // Split query: one joined query would multiply the rows of the four child collections.
    private static Task<ProductResponse?> FirstProductAsync(IQueryable<Product> query, CancellationToken cancellationToken)
        => query.AsNoTracking().OrderBy(x => x.Id).Select(ToProduct).AsSplitQuery().FirstOrDefaultAsync(cancellationToken);
}
