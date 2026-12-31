namespace Branch.Application.Procurement.PurchaseReceipts.Requests;

/// <summary>Goods that arrived for a purchase order. A later delivery of the same order is a new receipt.</summary>
/// <param name="OperationId">Chosen by the client for one receipt and repeated with every retry, so that it happens once.</param>
public sealed record PurchaseReceiptRequest(
    Guid OperationId, Guid PurchaseOrderId, IReadOnlyList<PurchaseReceiptLineRequest> Lines, string? DeliveryNoteNumber = null);
