using Branch.Application.Inventory.Stock.DTOs;
using Branch.Application.Inventory.Stock.Filters;
using Branch.Application.Inventory.Stock.ReadServices;
using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.ProductCatalog.BranchProducts.Errors;
using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.Stock.ReadServices;

/// <summary>
/// يقرأ مخزون الفرع الحالي مجمّعاً لكل منتج أو مفصّلاً لكل دفعة وموقع؛ تُحسب الصلاحية بتاريخ الفرع المحلي.
/// </summary>
public sealed class StockReadService(
    IBaseRepository<InventoryBalance> balances,
    IBaseRepository<InventoryBatch> batches,
    IBaseRepository<BranchProduct> products,
    IBaseRepository<Warehouse> warehouses,
    BranchCalendar calendar) : IStockReadService
{
    public async Task<Result<PagedResult<ProductStockResponse>>> SearchAsync(StockFilter filter, CancellationToken cancellationToken)
    {
        var stock = balances.Query().AsNoTracking();
        if (filter.WarehouseLocationId is { } locationId)
            stock = stock.Where(x => x.WarehouseLocationId == locationId);
        var query = products.Query().AsNoTracking().Where(x => stock.Any(b => b.ProductId == x.ProductId));
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.Sku.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.Sku).ThenBy(x => x.Id)
            .Select(x => new { x.ProductId, x.Sku, x.Name, UnitCode = x.Units.Where(u => u.IsInventoryBaseUnit).Select(u => u.Code).First() })
            .ToPagedResultAsync(filter, cancellationToken);

        // The totals of the page come in one second query, instead of five sums for every product row.
        var today = await calendar.GetBranchDateAsync(cancellationToken);
        var ids = page.Items.Select(x => x.ProductId).ToArray();
        var totals = ids.Length == 0 ? [] : await stock
            .Where(x => ids.Contains(x.ProductId))
            .Join(batches.Query(), x => x.InventoryBatchId, b => b.Id, (x, b) => new
            {
                Balance = x,
                CanBeIssued = b.Status == InventoryBatchStatus.Active && (b.ExpiryDate == null || b.ExpiryDate >= today)
            })
            .GroupBy(x => x.Balance.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                OnHand = g.Sum(x => x.Balance.OnHandQuantity),
                Reserved = g.Sum(x => x.Balance.ReservedQuantity),
                Quarantined = g.Sum(x => x.Balance.QuarantinedQuantity),
                OtherUnavailable = g.Sum(x => x.Balance.OtherUnavailableQuantity),
                Available = g.Sum(x => x.CanBeIssued
                    ? x.Balance.OnHandQuantity - x.Balance.ReservedQuantity - x.Balance.QuarantinedQuantity - x.Balance.OtherUnavailableQuantity
                    : 0m)
            })
            .ToDictionaryAsync(x => x.ProductId, cancellationToken);
        var items = page.Items.Select(x =>
        {
            var total = totals[x.ProductId];
            return new ProductStockResponse(x.ProductId, x.Sku, x.Name, x.UnitCode, total.OnHand, total.Reserved,
                total.Quarantined, total.OtherUnavailable, total.Available);
        });
        return Result<PagedResult<ProductStockResponse>>.Success(
            new PagedResult<ProductStockResponse>([.. items], page.PageNumber, page.PageSize, page.TotalCount));
    }

    public async Task<Result<IReadOnlyList<BatchStockResponse>>> GetBatchesAsync(
        Guid productId, bool includeCosts, CancellationToken cancellationToken)
    {
        if (!await products.ExistsAsync(x => x.ProductId == productId, cancellationToken))
            return Result<IReadOnlyList<BatchStockResponse>>.Failure(BranchProductErrors.NotFound(productId));

        var today = await calendar.GetBranchDateAsync(cancellationToken);
        // First expired, first out. Batches without an expiry date follow by the time of receipt (BRS-INV-011 and 012).
        var rows = await balances.Query().AsNoTracking()
            .Where(x => x.ProductId == productId && x.OnHandQuantity > 0)
            .Join(batches.Query(), x => x.InventoryBatchId, b => b.Id, (x, b) => new { Balance = x, Batch = b })
            .Join(warehouses.Query().SelectMany(x => x.Locations), x => x.Balance.WarehouseLocationId, l => l.Id,
                (x, l) => new { x.Balance, x.Batch, Location = l })
            .OrderBy(x => x.Batch.ExpiryDate == null).ThenBy(x => x.Batch.ExpiryDate).ThenBy(x => x.Batch.ReceivedAtUtc)
            .ThenBy(x => x.Batch.Id).ThenBy(x => x.Location.Code)
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<BatchStockResponse>>.Success([.. rows.Select(x => new BatchStockResponse(
            x.Batch.Id, x.Batch.BatchCode, x.Batch.ExpiryDate, x.Batch.ExpiryDate < today, x.Batch.ReceivedAtUtc, x.Batch.Status,
            x.Location.Id, x.Location.Code, x.Location.Name, x.Location.IsSellableLocation, x.Balance.OnHandQuantity,
            x.Balance.ReservedQuantity, x.Balance.QuarantinedQuantity, x.Balance.OtherUnavailableQuantity,
            x.Batch.CanBeIssuedOn(today) ? x.Balance.AvailableQuantity : 0m, includeCosts ? x.Batch.UnitCost : null))]);
    }
}
