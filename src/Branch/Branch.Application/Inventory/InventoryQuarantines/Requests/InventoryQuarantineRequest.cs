using Branch.Domain.Inventory.InventoryQuarantines;

namespace Branch.Application.Inventory.InventoryQuarantines.Requests;

/// <summary>Stops the sale of a quantity of one batch in one location, in the inventory base unit.</summary>
/// <param name="OperationId">Chosen by the client for one quarantine and repeated with every retry, so that it happens once.</param>
public sealed record InventoryQuarantineRequest(
    Guid OperationId, Guid InventoryBatchId, Guid WarehouseLocationId, decimal Quantity, InventoryQuarantineReason Reason,
    string? Description = null);
