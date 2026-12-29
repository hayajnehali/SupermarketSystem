using Branch.Application.Inventory.InventoryMovements.DTOs;
using Branch.Application.Inventory.InventoryMovements.Errors;
using Branch.Application.Inventory.InventoryMovements.Filters;
using Branch.Application.Inventory.InventoryMovements.ReadServices;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryMovements.ReadServices;

/// <summary>
/// ينفّذ البحث في دفتر حركات المخزون وقراءة الحركة الواحدة بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class InventoryMovementReadService(
    IBaseRepository<InventoryMovement> movements,
    IBaseRepository<InventoryBatch> batches,
    IBaseRepository<BranchProduct> products,
    IBaseRepository<Warehouse> warehouses) : IInventoryMovementReadService
{
    public async Task<Result<PagedResult<InventoryMovementSummaryResponse>>> SearchAsync(
        InventoryMovementFilter filter, CancellationToken cancellationToken)
    {
        var query = movements.Query().AsNoTracking();
        if (filter.ProductId is { } productId)
            query = query.Where(x => x.Lines.Any(l => l.ProductId == productId));
        if (filter.Type is { } type)
            query = query.Where(x => x.Type == type);
        if (filter.OccurredFromUtc is { } from)
            query = query.Where(x => x.OccurredAtUtc >= from);
        if (filter.OccurredToUtc is { } to)
            query = query.Where(x => x.OccurredAtUtc < to);

        var page = await query.OrderByDescending(x => x.OccurredAtUtc).ThenBy(x => x.Id)
            .Select(x => new InventoryMovementSummaryResponse(
                x.Id, x.MovementNumber, x.Type, x.OccurredAtUtc, x.ActorEmployeeId, x.ReasonDescription, x.Lines.Count))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<InventoryMovementSummaryResponse>>.Success(page);
    }

    public async Task<Result<InventoryMovementResponse>> GetAsync(
        Guid movementId, bool includeCosts, CancellationToken cancellationToken)
    {
        var allBatches = batches.Query();
        var allProducts = products.Query();
        var locations = warehouses.Query().SelectMany(x => x.Locations);
        return await movements.Query().AsNoTracking()
            .Where(x => x.Id == movementId)
            .Select(x => new InventoryMovementResponse(
                x.Id, x.MovementNumber, x.Type, x.SourceTransactionType, x.SourceTransactionId, x.OccurredAtUtc,
                x.ActorEmployeeId, x.DeviceId, x.ReasonDescription,
                x.Lines
                    .Join(allBatches, l => l.InventoryBatchId, b => b.Id, (l, b) => new { Line = l, Batch = b })
                    .LeftJoin(allProducts, l => l.Line.ProductId, p => p.ProductId, (l, p) => new { l.Line, l.Batch, Product = p })
                    .OrderBy(l => l.Product!.Sku).ThenBy(l => l.Line.Id)
                    .Select(l => new InventoryMovementLineResponse(
                        l.Line.ProductId, l.Product!.Sku, l.Product!.Name, l.Batch.Id, l.Batch.BatchCode, l.Batch.ExpiryDate,
                        locations.Where(w => w.Id == l.Line.SourceLocationId).Select(w => w.Code).FirstOrDefault(),
                        locations.Where(w => w.Id == l.Line.DestinationLocationId).Select(w => w.Code).FirstOrDefault(),
                        l.Line.Quantity, includeCosts ? l.Line.UnitCostSnapshot : null))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<InventoryMovementResponse>.Success(found)
            : Result<InventoryMovementResponse>.Failure(InventoryMovementErrors.NotFound(movementId));
    }
}
