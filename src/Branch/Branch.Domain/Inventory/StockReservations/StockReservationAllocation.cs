using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StockReservations;

/// <summary>
/// يمثل جزءاً من كمية الحجز مخصصاً لدفعة وموقع محددين، ويُدار حصراً من خلال StockReservation.
/// </summary>
public sealed class StockReservationAllocation : EntityBase
{
    private StockReservationAllocation()
    {
    }

    public Guid InventoryBatchId { get; private set; }
    public Guid WarehouseLocationId { get; private set; }
    public decimal AllocatedQuantity { get; private set; }

    internal static StockReservationAllocation Create(StockReservationAllocationInput input)
    {
        return new StockReservationAllocation
        {
            InventoryBatchId = input.Batch.Id,
            WarehouseLocationId = input.Location.Id,
            AllocatedQuantity = input.AllocatedQuantity
        };
    }
}
