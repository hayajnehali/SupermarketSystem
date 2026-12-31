using Branch.Application.Abstractions;
using Branch.Application.Inventory;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.Errors;
using Branch.Application.Inventory.InventoryMovements.Models;
using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.Stock.Errors;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.Procurement.BranchPurchaseOrders.Errors;
using Branch.Application.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Application.Procurement.PurchaseReceipts.Errors;
using Branch.Application.Procurement.PurchaseReceipts.Models;
using Branch.Application.Procurement.PurchaseReceipts.Repositories;
using Branch.Application.Procurement.PurchaseReceipts.Requests;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Branch.Domain.Procurement.PurchaseReceipts;
using Branch.Domain.ProductCatalog.BranchProducts;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Procurement.PurchaseReceipts.Services;

/// <summary>
/// يستلم البضاعة مقابل أمر شراء: ما يخص الأمر يصبح متاحاً فوراً، والزائد يدخل غير متاح حتى يقرر المركز (TD-63).
/// </summary>
public sealed class PurchaseReceiptService(
    IBranchPurchaseOrderRepository orders,
    IPurchaseReceiptRepository receipts,
    IBranchProductRepository products,
    IWarehouseRepository warehouses,
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    IInventoryMovementRepository movements,
    InventoryMovementRecorder recorder,
    IBranchUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<Guid>> ReceiveGoodsAsync(PurchaseReceiptRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);
        if (await movements.OperationExistsAsync(request.OperationId, cancellationToken))
            return Result<Guid>.Failure(InventoryMovementErrors.AlreadyRecorded);
        var known = await orders.GetByPurchaseOrderIdsAsync([request.PurchaseOrderId], cancellationToken);
        if (!known.TryGetValue(request.PurchaseOrderId, out var order))
            return Result<Guid>.Failure(BranchPurchaseOrderErrors.NotFound(request.PurchaseOrderId));

        var now = clock.UtcNow.UtcDateTime;
        var received = await receipts.GetReceivedLinesAsync(order.PurchaseOrderId, cancellationToken);
        var started = ApplicationResults.RunDomainAction(PurchaseReceiptErrors.RuleViolation,
            () => order.RegisterReceipt(received.Select(x => x.RevisionNumber), now));
        if (!started.IsSuccess)
            return Result<Guid>.Failure(started.Errors);

        var resolved = await ValidateAndBuildLinesAsync(order, received, request.Lines, now, cancellationToken);
        if (!resolved.IsSuccess)
            return Result<Guid>.Failure(resolved.Errors);

        var created = ApplicationResults.RunDomainAction(PurchaseReceiptErrors.RuleViolation, () =>
        {
            var receipt = PurchaseReceipt.Receive(order.PurchaseOrderId, order.RevisionNumber, order.SupplierId, actor.RequireBranchId(),
                request.DeliveryNoteNumber, actor.RequireEmployeeId(), now, [.. resolved.Data.Select(x => x.Item)]);
            var lines = receipt.Lines.Zip(resolved.Data, (line, source) => CreateBatchAndBalance(line, source, now)).ToArray();
            recorder.RecordMovement(InventoryMovementType.Receipt, InventorySources.PurchaseReceipt, receipt.Id, request.OperationId, lines);
            return receipt;
        });
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);

        receipts.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    /// <summary>Takes the excess that Central refused out of the stock, once it is handed back to the supplier.</summary>
    public async Task<Result> ReturnRefusedExcessAsync(Guid purchaseReceiptId, CancellationToken cancellationToken = default)
    {
        if (await receipts.GetByIdAsync(purchaseReceiptId, cancellationToken) is not { } receipt)
            return Result.Failure(PurchaseReceiptErrors.NotFound(purchaseReceiptId));

        var now = clock.UtcNow.UtcDateTime;
        var returned = ApplicationResults.RunDomainAction(PurchaseReceiptErrors.RuleViolation,
            () => receipt.ReturnRefusedExcess(actor.RequireEmployeeId(), now));
        if (!returned.IsSuccess)
            return returned;

        var lineIds = returned.Data.Select(x => x.Id).ToArray();
        var sources = await batches.GetByReceiptLineIdsAsync(lineIds, cancellationToken);
        var stock = (await balances.GetByBatchesAsync([.. sources.Values.Select(x => x.Id)], cancellationToken)).ToLookup(x => x.InventoryBatchId);
        var owners = await warehouses.GetByLocationIdsAsync([.. returned.Data.Select(x => x.WarehouseLocationId).Distinct()], cancellationToken);
        var issued = ApplicationResults.RunDomainAction(PurchaseReceiptErrors.RuleViolation, () =>
        {
            var lines = returned.Data.Select(line =>
            {
                var batch = sources[line.Id];
                var quantity = line.ToBaseUnits(line.ReceivedQuantity - line.AcceptedQuantity);
                stock[batch.Id].Single(x => x.WarehouseLocationId == line.WarehouseLocationId).RemoveUnavailableReturnedToSupplier(quantity, now);
                if (stock[batch.Id].All(x => x.OnHandQuantity == 0))
                    batch.MarkDepleted(0, 0, 0, 0);
                return new InventoryMovementLineInput(batch, quantity, SourceLocation: FindActiveLocation(owners, line.WarehouseLocationId));
            }).ToArray();
            // The receipt already prevents a second return, so the operation needs no identity from the client.
            recorder.RecordMovement(InventoryMovementType.ExcessReturn, InventorySources.PurchaseReceipt, receipt.Id, Guid.NewGuid(), lines);
        });
        return issued.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : issued;
    }

    private async Task<Result<IReadOnlyList<ResolvedLine>>> ValidateAndBuildLinesAsync(BranchPurchaseOrder order,
        IReadOnlyList<ReceivedOrderLine> received, IReadOnlyList<PurchaseReceiptLineRequest> lines, DateTime now, CancellationToken cancellationToken)
    {
        var orderLines = order.Lines.ToDictionary(x => x.PurchaseOrderLineId);
        var known = await products.GetByProductIdsAsync(
            [.. lines.Where(x => orderLines.ContainsKey(x.PurchaseOrderLineId)).Select(x => orderLines[x.PurchaseOrderLineId].ProductId).Distinct()],
            cancellationToken);
        var owners = await warehouses.GetByLocationIdsAsync([.. lines.Select(x => x.WarehouseLocationId).Distinct()], cancellationToken);
        var outstanding = orderLines.Values.ToDictionary(x => x.PurchaseOrderLineId, x => x.OrderedQuantity
            - received.Where(r => r.PurchaseOrderLineId == x.PurchaseOrderLineId).Sum(r => r.WithinOrderQuantity));

        var resolved = new List<ResolvedLine>(lines.Count);
        var errors = new List<Error>();
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            string Field(string name) => $"{nameof(PurchaseReceiptRequest.Lines)}[{index}].{name}";
            if (!orderLines.TryGetValue(line.PurchaseOrderLineId, out var orderLine))
                errors.Add(PurchaseReceiptErrors.OrderLineNotFound(Field(nameof(line.PurchaseOrderLineId))));
            else if (!known.TryGetValue(orderLine.ProductId, out var product)
                || product.Units.SingleOrDefault(x => x.ProductUnitId == orderLine.ProductUnitId) is not { } unit)
                errors.Add(PurchaseReceiptErrors.ProductNotReceived(Field(nameof(line.PurchaseOrderLineId))));
            else if (decimal.Round(line.Quantity, unit.QuantityPrecision) != line.Quantity)
                errors.Add(StockErrors.QuantityTooPrecise(Field(nameof(line.Quantity)), unit.QuantityPrecision));
            else if (product.GetFactorToBaseUnit(unit.ProductUnitId, now) is not { } factor)
                errors.Add(PurchaseReceiptErrors.NoConversion(Field(nameof(line.PurchaseOrderLineId))));
            else if (!CanBeStoredInBaseUnit(product, line.Quantity * factor))
                errors.Add(PurchaseReceiptErrors.InexactConversion(Field(nameof(line.Quantity))));
            else if (product.RequiresExpiryTracking && line.ExpiryDate is null)
                errors.Add(StockErrors.ExpiryDateRequired(Field(nameof(line.ExpiryDate))));
            else if (FindActiveLocation(owners, line.WarehouseLocationId) is not { } location)
                errors.Add(StockErrors.LocationNotAvailable(Field(nameof(line.WarehouseLocationId))));
            else
            {
                var item = new PurchaseReceiptItem(orderLine.PurchaseOrderLineId, orderLine.ProductId, orderLine.ProductUnitId,
                    orderLine.OrderedQuantity, outstanding[orderLine.PurchaseOrderLineId], line.Quantity, orderLine.UnitPurchasePrice,
                    factor, location.Id, line.ExpiryDate, line.BatchCode);
                // A second line of the same order line only gets what the first one left.
                outstanding[orderLine.PurchaseOrderLineId] = Math.Max(0m, item.OutstandingQuantity - line.Quantity);
                resolved.Add(new ResolvedLine(item, product, location));
            }
        }

        return errors.Count == 0
            ? Result<IReadOnlyList<ResolvedLine>>.Success(resolved)
            : Result<IReadOnlyList<ResolvedLine>>.Failure(errors);
    }

    private InventoryMovementLineInput CreateBatchAndBalance(PurchaseReceiptLine line, ResolvedLine source, DateTime now)
    {
        var baseUnitId = source.Product.Units.Single(x => x.IsInventoryBaseUnit).ProductUnitId;
        var quantity = line.ToBaseUnits(line.ReceivedQuantity);
        var batch = InventoryBatch.Create(line.ProductId, baseUnitId, source.Location.WarehouseId, now, quantity,
            decimal.Round(line.UnitCost / line.BaseUnitFactor, InventoryLimits.UnitCostDecimals), source.Product.RequiresExpiryTracking,
            line.ExpiryDate, line.BatchCode, sourcePurchaseReceiptLineId: line.Id);
        var balance = InventoryBalance.Create(line.ProductId, baseUnitId, source.Location.Id, batch.Id, now);
        balance.Receive(quantity, now);
        if (line.ExcessQuantity > 0)
            balance.MarkOtherUnavailable(line.ToBaseUnits(line.ExcessQuantity), now);
        batches.Add(batch);
        balances.Add(balance);
        return new InventoryMovementLineInput(batch, quantity, DestinationLocation: source.Location);
    }

    private static bool CanBeStoredInBaseUnit(BranchProduct product, decimal baseQuantity)
        => decimal.Round(baseQuantity, product.Units.Single(x => x.IsInventoryBaseUnit).QuantityPrecision) == baseQuantity
            && baseQuantity <= InventoryLimits.MaxQuantity;

    private static WarehouseLocation? FindActiveLocation(IReadOnlyList<Warehouse> owners, Guid locationId)
        => owners.Select(x => x.FindActiveLocation(locationId)).FirstOrDefault(x => x is not null);

    private sealed record ResolvedLine(PurchaseReceiptItem Item, BranchProduct Product, WarehouseLocation Location);
}
