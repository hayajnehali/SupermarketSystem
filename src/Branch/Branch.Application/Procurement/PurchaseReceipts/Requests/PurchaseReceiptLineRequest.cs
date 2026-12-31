namespace Branch.Application.Procurement.PurchaseReceipts.Requests;

/// <summary>
/// The quantity that arrived, in the unit of the order line. An order line can appear more than once, for example with
/// two expiry dates; every line becomes its own batch.
/// </summary>
public sealed record PurchaseReceiptLineRequest(
    Guid PurchaseOrderLineId, decimal Quantity, Guid WarehouseLocationId, DateOnly? ExpiryDate = null, string? BatchCode = null);
