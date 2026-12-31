using Branch.Application.Abstractions;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.Models;
using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.OpeningStock.Requests;
using Branch.Application.Inventory.Stock.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.ProductCatalog.BranchProducts.Models;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Inventory.OpeningStock.Services;

/// <summary>
/// يسجّل البضاعة الموجودة أصلاً في الفرع مرة واحدة لكل منتج، قبل أي حركة أخرى له؛ بعدها لا تتغير الكمية يدوياً في الفرع (TD-62).
/// </summary>
public sealed class OpeningStockService(
    IBranchProductRepository products,
    IWarehouseRepository warehouses,
    IInventoryMovementRepository movements,
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    InventoryMovementRecorder recorder,
    IBranchUnitOfWork unitOfWork,
    IClock clock,
    RequestValidator validator)
{
    public async Task<Result> EnterOpeningStockAsync(OpeningStockRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await products.FindStockProductAsync(request.ProductId, cancellationToken) is not { IsActive: true } product)
            return Result.Failure(StockErrors.ProductNotAvailable);
        if (await movements.AnyForProductAsync(product.ProductId, cancellationToken))
            return Result.Failure(StockErrors.OpeningStockClosed);

        var owners = await warehouses.GetByLocationIdsAsync([.. request.Lines.Select(x => x.WarehouseLocationId).Distinct()], cancellationToken);
        var locations = request.Lines.Select(x => FindActiveLocation(owners, x.WarehouseLocationId)).ToArray();
        var errors = request.Lines.SelectMany((line, index) => ValidateLine(line, index, product, locations[index])).ToArray();
        if (errors.Length > 0)
            return Result.Failure(errors);

        var received = ApplicationResults.RunDomainAction(StockErrors.RuleViolation, () =>
        {
            var lines = request.Lines.Select((line, index) => CreateBatchAndBalance(product, line, locations[index]!)).ToArray();
            // The product identifies the operation, so two parallel entries for it cannot both be saved.
            recorder.RecordMovement(InventoryMovementType.OpeningStock, InventorySources.OpeningStock, product.ProductId, product.ProductId, lines);
        });
        return received.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : received;
    }

    private InventoryMovementLineInput CreateBatchAndBalance(StockProduct product, OpeningStockLineRequest line, WarehouseLocation location)
    {
        var now = clock.UtcNow.UtcDateTime;
        var batch = InventoryBatch.Create(product.ProductId, product.BaseUnitId, location.WarehouseId, now, line.Quantity,
            line.UnitCost, product.RequiresExpiryTracking, line.ExpiryDate, line.BatchCode);
        var balance = InventoryBalance.Create(product.ProductId, product.BaseUnitId, location.Id, batch.Id, now);
        balance.Receive(line.Quantity, now);
        batches.Add(batch);
        balances.Add(balance);
        return new InventoryMovementLineInput(batch, line.Quantity, DestinationLocation: location);
    }

    private static WarehouseLocation? FindActiveLocation(IReadOnlyList<Warehouse> owners, Guid locationId)
        => owners.Select(x => x.FindActiveLocation(locationId)).FirstOrDefault(x => x is not null);

    private static IEnumerable<Error> ValidateLine(
        OpeningStockLineRequest line, int index, StockProduct product, WarehouseLocation? location)
    {
        string Field(string name) => $"{nameof(OpeningStockRequest.Lines)}[{index}].{name}";
        if (!product.HasAllowedPrecision(line.Quantity))
            yield return StockErrors.QuantityTooPrecise(Field(nameof(line.Quantity)), product.QuantityPrecision);
        if (product.RequiresExpiryTracking && line.ExpiryDate is null)
            yield return StockErrors.ExpiryDateRequired(Field(nameof(line.ExpiryDate)));
        if (location is null)
            yield return StockErrors.LocationNotAvailable(Field(nameof(line.WarehouseLocationId)));
    }
}
