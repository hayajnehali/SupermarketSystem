using Branch.Application.Abstractions;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.Errors;
using Branch.Application.Inventory.InventoryMovements.Models;
using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.InventoryQuarantines.Errors;
using Branch.Application.Inventory.InventoryQuarantines.Repositories;
using Branch.Application.Inventory.InventoryQuarantines.Requests;
using Branch.Application.Inventory.Stock.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.InventoryQuarantines;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Inventory.InventoryQuarantines.Services;

/// <summary>
/// يعزل كمية تالفة أو منتهية فيتوقف بيعها فوراً، ويعيدها إلى البيع بعد الفحص؛ الإتلاف يحتاج موافقة المركز ولا ينفَّذ هنا.
/// </summary>
/// <remarks>A deactivated product can still be quarantined, because its remaining stock can be damaged too.</remarks>
public sealed class InventoryQuarantineService(
    IInventoryQuarantineRepository quarantines,
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    IBranchProductRepository products,
    IWarehouseRepository warehouses,
    IInventoryMovementRepository movements,
    InventoryMovementRecorder recorder,
    BranchCalendar calendar,
    IBranchUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<Guid>> QuarantineAsync(InventoryQuarantineRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);
        if (await movements.OperationExistsAsync(request.OperationId, cancellationToken))
            return Result<Guid>.Failure(InventoryMovementErrors.AlreadyRecorded);
        if (await FindBatchWithBalancesAsync(request.InventoryBatchId, request.WarehouseLocationId, cancellationToken) is not { } stock)
            return Result<Guid>.Failure(StockErrors.BatchNotFound);
        if (await products.FindStockProductAsync(stock.Batch.ProductId, cancellationToken) is not { } product)
            return Result<Guid>.Failure(StockErrors.ProductNotAvailable);
        if (!product.HasAllowedPrecision(request.Quantity))
            return Result<Guid>.Failure(StockErrors.QuantityTooPrecise(nameof(request.Quantity), product.QuantityPrecision));

        var now = clock.UtcNow.UtcDateTime;
        var created = ApplicationResults.RunDomainAction(StockErrors.RuleViolation, () =>
        {
            stock.Balance.Quarantine(request.Quantity, now);
            var quarantine = InventoryQuarantine.Create(stock.Batch.Id, stock.Location.Id, request.Quantity, request.Reason,
                actor.RequireEmployeeId(), now, request.Description);
            recorder.RecordMovement(InventoryMovementType.Quarantine, InventorySources.Quarantine, quarantine.Id, request.OperationId,
                [stock.CreateMovementLine(request.Quantity)], request.Description);
            if (stock.Batch.Status == InventoryBatchStatus.Active && stock.IsFullyQuarantined)
                stock.Batch.MarkFullyQuarantined(stock.OnHand, stock.Reserved, stock.Quarantined, stock.OtherUnavailable);
            return quarantine;
        });
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        quarantines.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> ReleaseAsync(
        Guid quarantineId, QuarantineReleaseRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await quarantines.GetByIdAsync(quarantineId, cancellationToken) is not { } quarantine)
            return Result.Failure(InventoryQuarantineErrors.NotFound(quarantineId));
        if (await FindBatchWithBalancesAsync(quarantine.InventoryBatchId, quarantine.WarehouseLocationId, cancellationToken) is not { } stock)
            return Result.Failure(StockErrors.BatchNotFound);

        var today = await calendar.GetBranchDateAsync(cancellationToken);
        var released = ApplicationResults.RunDomainAction(StockErrors.RuleViolation, () =>
        {
            quarantine.ReleaseToSellable();
            stock.Balance.ReleaseQuarantine(quarantine.Quantity, clock.UtcNow.UtcDateTime);
            // The status of the quarantine already prevents a second release, so the operation needs no identity from the client.
            recorder.RecordMovement(InventoryMovementType.QuarantineRelease, InventorySources.Quarantine, quarantine.Id, Guid.NewGuid(),
                [stock.CreateMovementLine(quarantine.Quantity)], request.Reason);
            if (stock.Batch.Status == InventoryBatchStatus.Quarantined)
                stock.Batch.RestoreAfterQuarantineRelease(stock.OnHand, stock.Quarantined, today);
        });
        return released.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : released;
    }

    private async Task<LocatedStock?> FindBatchWithBalancesAsync(Guid batchId, Guid locationId, CancellationToken cancellationToken)
    {
        var all = await balances.GetByBatchAsync(batchId, cancellationToken);
        return all.SingleOrDefault(x => x.WarehouseLocationId == locationId) is { } balance
            && await batches.GetByIdAsync(batchId, cancellationToken) is { } batch
            && (await warehouses.GetByIdAsync(batch.WarehouseId, cancellationToken))?.FindActiveLocation(locationId) is { } location
                ? new LocatedStock(batch, balance, location, all)
                : null;
    }

    /// <summary>One balance together with all balances of its batch, whose totals decide the status of the batch.</summary>
    private sealed record LocatedStock(
        InventoryBatch Batch, InventoryBalance Balance, WarehouseLocation Location, IReadOnlyList<InventoryBalance> All)
    {
        public decimal OnHand => All.Sum(x => x.OnHandQuantity);
        public decimal Reserved => All.Sum(x => x.ReservedQuantity);
        public decimal Quarantined => All.Sum(x => x.QuarantinedQuantity);
        public decimal OtherUnavailable => All.Sum(x => x.OtherUnavailableQuantity);
        public bool IsFullyQuarantined => Quarantined == OnHand;

        // A quarantine does not move the goods, so both locations of the movement are the same.
        public InventoryMovementLineInput CreateMovementLine(decimal quantity) => new(Batch, quantity, Location, Location);
    }
}
