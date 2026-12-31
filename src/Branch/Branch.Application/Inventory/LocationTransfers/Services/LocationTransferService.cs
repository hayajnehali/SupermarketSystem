using Branch.Application.Abstractions;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.Errors;
using Branch.Application.Inventory.InventoryMovements.Models;
using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.LocationTransfers.Requests;
using Branch.Application.Inventory.Stock.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryMovements;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Inventory.LocationTransfers.Services;

/// <summary>
/// ينقل كمية متاحة من دفعة بين موقعين في المستودع نفسه؛ مجموع مخزون الفرع لا يتغير (BRS-INV-007).
/// </summary>
/// <remarks>A deactivated product can still be moved, because its remaining stock has to go somewhere.</remarks>
public sealed class LocationTransferService(
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    IBranchProductRepository products,
    IWarehouseRepository warehouses,
    IInventoryMovementRepository movements,
    InventoryMovementRecorder recorder,
    IBranchUnitOfWork unitOfWork,
    IClock clock,
    RequestValidator validator)
{
    public async Task<Result> TransferAsync(LocationTransferRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await movements.OperationExistsAsync(request.OperationId, cancellationToken))
            return Result.Failure(InventoryMovementErrors.AlreadyRecorded);

        var batchBalances = await balances.GetByBatchAsync(request.InventoryBatchId, cancellationToken);
        if (batchBalances.SingleOrDefault(x => x.WarehouseLocationId == request.SourceLocationId) is not { } source
            || await batches.GetByIdAsync(request.InventoryBatchId, cancellationToken) is not { } batch)
            return Result.Failure(StockErrors.BatchNotFound);
        if (await products.FindStockProductAsync(batch.ProductId, cancellationToken) is not { } product)
            return Result.Failure(StockErrors.ProductNotAvailable);
        if (!product.HasAllowedPrecision(request.Quantity))
            return Result.Failure(StockErrors.QuantityTooPrecise(nameof(request.Quantity), product.QuantityPrecision));
        // The cost and the origin of a batch belong to one warehouse, so both locations must be in it.
        var warehouse = await warehouses.GetByIdAsync(batch.WarehouseId, cancellationToken);
        if (warehouse?.FindActiveLocation(request.SourceLocationId) is not { } sourceLocation)
            return Result.Failure(StockErrors.LocationNotAvailable(nameof(request.SourceLocationId)));
        if (warehouse.FindActiveLocation(request.DestinationLocationId) is not { } destinationLocation)
            return Result.Failure(StockErrors.LocationNotAvailable(nameof(request.DestinationLocationId)));

        var now = clock.UtcNow.UtcDateTime;
        var moved = ApplicationResults.RunDomainAction(StockErrors.RuleViolation, () =>
        {
            source.Issue(request.Quantity, now);
            var destination = batchBalances.SingleOrDefault(x => x.WarehouseLocationId == destinationLocation.Id);
            if (destination is null)
                balances.Add(destination = InventoryBalance.Create(
                    batch.ProductId, batch.ProductUnitId, destinationLocation.Id, batch.Id, now));
            destination.Receive(request.Quantity, now);
            recorder.RecordMovement(InventoryMovementType.LocationTransfer, InventorySources.LocationTransfer, request.OperationId, request.OperationId,
                [new InventoryMovementLineInput(batch, request.Quantity, sourceLocation, destinationLocation)], request.Reason);
        });
        return moved.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : moved;
    }
}
