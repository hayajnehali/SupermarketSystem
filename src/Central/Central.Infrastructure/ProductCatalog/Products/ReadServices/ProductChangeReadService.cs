using Central.Application.ProductCatalog.Products.ReadServices;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.ProductCatalog.Products.ReadServices;

/// <summary>
/// يقرأ المنتجات التي تغيّرت هي أو وحداتها أو باركوداتها أو تحويلاتها، لإرسالها إلى الفروع.
/// </summary>
public sealed class ProductChangeReadService(IBaseRepository<Product> products) : IProductChangeReadService
{
    public async Task<Result<ChangesResponse<ProductContent>>> GetChangedProductsAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken)
    {
        // Activating a draft changes its own row, so a product that was left out here is sent then.
        var published = products.Query().AsNoTracking().Where(x => x.Status != ProductStatus.Draft);
        var changes = published.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) })
            .Concat(published.SelectMany(x => x.Units, (x, u) => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(u.RowVersion) }))
            .Concat(published.SelectMany(x => x.Barcodes, (x, b) => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(b.RowVersion) }))
            .Concat(published.SelectMany(x => x.UnitConversions, (x, c) => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(c.RowVersion) }));
        var page = await ChangeFeed.ReadChangedPageAsync(published, changes, request.KnownSequence, cancellationToken);

        // Split query: one joined query would multiply the rows of the three child collections.
        var items = page.AggregateIds.Count == 0 ? [] : await published
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.Id)
            .Select(x => new ProductContent(
                x.Id, x.Sku, x.Name.Arabic, x.Name.English, x.RequiresExpiryTracking, x.Status == ProductStatus.Active,
                x.Units.Select(u => new ProductUnitContent(
                    u.Id, u.Code, u.Name.Arabic, u.Name.English, u.IsInventoryBaseUnit, u.IsSellable, u.IsOpenPackAllowed,
                    u.IsWeightBased, u.QuantityPrecision, u.IsActive)).ToList(),
                x.Barcodes.Select(b => new ProductBarcodeContent(b.Id, b.Value, b.ProductUnitId, b.IsActive)).ToList(),
                x.UnitConversions.Select(c => new ProductUnitConversionContent(
                    c.Id, c.FromProductUnitId, c.ToProductUnitId, c.ConversionFactor, c.EffectiveFromUtc, c.EffectiveToUtc)).ToList()))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        return Result<ChangesResponse<ProductContent>>.Success(new(branchId, page.Sequence, page.HasMore, items));
    }
}
