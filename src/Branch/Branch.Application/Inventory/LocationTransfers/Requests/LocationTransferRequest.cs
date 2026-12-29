namespace Branch.Application.Inventory.LocationTransfers.Requests;

/// <summary>Moves a quantity of one batch between two locations of the same warehouse, in the inventory base unit.</summary>
/// <param name="OperationId">Chosen by the client for one transfer and repeated with every retry, so that it happens once.</param>
public sealed record LocationTransferRequest(
    Guid OperationId, Guid InventoryBatchId, Guid SourceLocationId, Guid DestinationLocationId, decimal Quantity, string? Reason = null);
