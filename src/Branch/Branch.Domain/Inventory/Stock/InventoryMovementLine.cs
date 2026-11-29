using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Stock;

/// <summary>
/// يمثل سطراً تاريخياً تابعاً لحركة مخزنية، ويحتفظ بالدفعة والتكلفة الفعلية والموقعين عند الحاجة.
/// </summary>
public sealed class InventoryMovementLine : EntityBase
{
    private InventoryMovementLine()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public Guid? SourceLocationId { get; private set; }
    public Guid? DestinationLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal LineValue { get; private set; }

    internal static InventoryMovementLine Create(InventoryMovementType movementType, InventoryMovementLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Batch);

        if (input.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Movement quantity must be positive.");

        if (movementType is InventoryMovementType.Receipt or InventoryMovementType.BranchTransferIn
            && input.DestinationLocation is null)
            throw new ArgumentException("This movement type requires a destination location.", nameof(input));

        if (movementType is InventoryMovementType.SaleIssue or InventoryMovementType.BranchTransferOut or InventoryMovementType.Disposal
            && input.SourceLocation is null)
            throw new ArgumentException("This movement type requires a source location.", nameof(input));

        if (movementType == InventoryMovementType.LocationTransfer
            && (input.SourceLocation is null || input.DestinationLocation is null))
            throw new ArgumentException("A location transfer requires both source and destination locations.", nameof(input));

        if (input.SourceLocation is not null && input.SourceLocation.WarehouseId != input.Batch.WarehouseId)
            throw new ArgumentException("The source location must belong to the inventory batch warehouse.", nameof(input));

        if (input.DestinationLocation is not null && input.DestinationLocation.WarehouseId != input.Batch.WarehouseId)
            throw new ArgumentException("The destination location must belong to the inventory batch warehouse.", nameof(input));

        return new InventoryMovementLine
        {
            ProductId = input.Batch.ProductId,
            ProductUnitId = input.Batch.ProductUnitId,
            InventoryBatchId = input.Batch.Id,
            SourceLocationId = input.SourceLocation?.Id,
            DestinationLocationId = input.DestinationLocation?.Id,
            Quantity = input.Quantity,
            UnitCostSnapshot = input.Batch.UnitCost,
            LineValue = checked(input.Quantity * input.Batch.UnitCost)
        };
    }
}
