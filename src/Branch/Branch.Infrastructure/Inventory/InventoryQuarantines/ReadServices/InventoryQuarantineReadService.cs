using Branch.Application.Inventory.InventoryQuarantines.DTOs;
using Branch.Application.Inventory.InventoryQuarantines.Errors;
using Branch.Application.Inventory.InventoryQuarantines.Filters;
using Branch.Application.Inventory.InventoryQuarantines.ReadServices;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryQuarantines;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryQuarantines.ReadServices;

/// <summary>
/// ينفّذ البحث عن الكميات المعزولة وقراءتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class InventoryQuarantineReadService(
    IBaseRepository<InventoryQuarantine> quarantines,
    IBaseRepository<InventoryBatch> batches,
    IBaseRepository<BranchProduct> products,
    IBaseRepository<Warehouse> warehouses) : IInventoryQuarantineReadService
{
    public async Task<Result<PagedResult<InventoryQuarantineResponse>>> SearchAsync(
        InventoryQuarantineFilter filter, CancellationToken cancellationToken)
    {
        var query = quarantines.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.ProductId is { } productId)
            query = query.Where(x => batches.Query().Any(b => b.Id == x.InventoryBatchId && b.ProductId == productId));

        var page = await ToResponses(query.OrderByDescending(x => x.RecordedAtUtc).ThenBy(x => x.Id))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<InventoryQuarantineResponse>>.Success(page);
    }

    public async Task<Result<InventoryQuarantineResponse>> GetAsync(Guid quarantineId, CancellationToken cancellationToken)
        => await ToResponses(quarantines.Query().AsNoTracking().Where(x => x.Id == quarantineId))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<InventoryQuarantineResponse>.Success(found)
            : Result<InventoryQuarantineResponse>.Failure(InventoryQuarantineErrors.NotFound(quarantineId));

    private IQueryable<InventoryQuarantineResponse> ToResponses(IQueryable<InventoryQuarantine> query)
    {
        var locations = warehouses.Query().SelectMany(x => x.Locations);
        return query
            .Join(batches.Query(), x => x.InventoryBatchId, b => b.Id, (x, b) => new { Quarantine = x, Batch = b })
            .Join(locations, x => x.Quarantine.WarehouseLocationId, l => l.Id, (x, l) => new { x.Quarantine, x.Batch, Location = l })
            .LeftJoin(products.Query(), x => x.Batch.ProductId, p => p.ProductId, (x, p) => new InventoryQuarantineResponse(
                x.Quarantine.Id, x.Batch.ProductId, p!.Sku, p!.Name, x.Batch.Id, x.Batch.BatchCode, x.Batch.ExpiryDate,
                x.Location.Id, x.Location.Code, x.Quarantine.Quantity, x.Quarantine.Reason, x.Quarantine.ReasonDescription,
                x.Quarantine.Status, x.Quarantine.RecordedByEmployeeId, x.Quarantine.RecordedAtUtc));
    }
}
