using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryMovements;

/// <summary>
/// يمثل سطراً تاريخياً تابعاً لحركة مخزنية؛ يفرض موقع المصدر والوجهة وفق نوع الحركة ويحفظ الدفعة والتكلفة الفعلية.
/// </summary>
public sealed class InventoryMovementLine : EntityBase
{
    private InventoryMovementLine()
    {
    }

    public Guid InventoryMovementId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public Guid? SourceLocationId { get; private set; }
    public Guid? DestinationLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal LineValue { get; private set; }
    public Guid? SourceStocktakeVarianceDecisionAllocationId { get; private set; }

    internal static InventoryMovementLine Create(Guid inventoryMovementId, InventoryMovementType movementType, InventoryMovementLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Batch);

        if (input.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Movement quantity must be positive.");

        ValidateLocationMatrix(movementType, input);
        ValidateVarianceAllocation(movementType, input.SourceStocktakeVarianceDecisionAllocationId);

        if (movementType == InventoryMovementType.StocktakeAdjustment
            && input.Batch.SourceStocktakeVarianceDecisionAllocationId is Guid batchAllocationId
            && batchAllocationId != input.SourceStocktakeVarianceDecisionAllocationId)
            throw new InvalidOperationException("The adjustment batch must match its approved variance allocation identity.");

        if (input.SourceLocation is not null && input.SourceLocation.WarehouseId != input.Batch.WarehouseId)
            throw new ArgumentException("The source location must belong to the inventory batch warehouse.", nameof(input));

        if (input.DestinationLocation is not null && input.DestinationLocation.WarehouseId != input.Batch.WarehouseId)
            throw new ArgumentException("The destination location must belong to the inventory batch warehouse.", nameof(input));

        return new InventoryMovementLine
        {
            InventoryMovementId = inventoryMovementId,
            ProductId = input.Batch.ProductId,
            ProductUnitId = input.Batch.ProductUnitId,
            InventoryBatchId = input.Batch.Id,
            SourceLocationId = input.SourceLocation?.Id,
            DestinationLocationId = input.DestinationLocation?.Id,
            Quantity = input.Quantity,
            UnitCostSnapshot = input.Batch.UnitCost,
            LineValue = checked(input.Quantity * input.Batch.UnitCost),
            SourceStocktakeVarianceDecisionAllocationId = input.SourceStocktakeVarianceDecisionAllocationId
        };
    }

    private static void ValidateLocationMatrix(InventoryMovementType movementType, InventoryMovementLineInput input)
    {
        var hasSource = input.SourceLocation is not null;
        var hasDestination = input.DestinationLocation is not null;

        switch (movementType)
        {
            case InventoryMovementType.Receipt:
            case InventoryMovementType.SaleReturn:
            case InventoryMovementType.BranchTransferIn:
            case InventoryMovementType.OpeningStock:
                if (hasSource || !hasDestination)
                    throw new ArgumentException("This movement type requires only a destination location.", nameof(input));
                break;

            case InventoryMovementType.SaleIssue:
            case InventoryMovementType.BranchTransferOut:
            case InventoryMovementType.Disposal:
            case InventoryMovementType.ExcessReturn:
                if (!hasSource || hasDestination)
                    throw new ArgumentException("This movement type requires only a source location.", nameof(input));
                break;

            case InventoryMovementType.LocationTransfer:
                if (!hasSource || !hasDestination || input.SourceLocation!.Id == input.DestinationLocation!.Id)
                    throw new ArgumentException("A location transfer requires two different source and destination locations.", nameof(input));
                break;

            case InventoryMovementType.Quarantine:
            case InventoryMovementType.QuarantineRelease:
                if (!hasSource || !hasDestination || input.SourceLocation!.Id != input.DestinationLocation!.Id)
                    throw new ArgumentException("Quarantine movements require source and destination to be the same physical location.", nameof(input));
                break;

            case InventoryMovementType.StocktakeAdjustment:
            case InventoryMovementType.ManualAdjustment:
                if (hasSource == hasDestination)
                    throw new ArgumentException("An adjustment requires exactly one source location for a decrease or destination location for an increase.", nameof(input));
                break;

            case InventoryMovementType.Reversal:
                if (!hasSource && !hasDestination)
                    throw new ArgumentException("A reversal line must identify the location affected by the original movement.", nameof(input));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(movementType));
        }
    }

    private static void ValidateVarianceAllocation(
        InventoryMovementType movementType,
        Guid? allocationId)
    {
        if (allocationId == Guid.Empty)
            throw new ArgumentException("Stocktake variance allocation ID cannot be empty when provided.", nameof(allocationId));

        if (movementType == InventoryMovementType.StocktakeAdjustment && allocationId is null)
            throw new ArgumentException("A stocktake adjustment line must reference its approved batch allocation.", nameof(allocationId));

        if (movementType != InventoryMovementType.StocktakeAdjustment && allocationId is not null)
            throw new ArgumentException("Only stocktake adjustment lines can reference a variance allocation.", nameof(allocationId));
    }
}
