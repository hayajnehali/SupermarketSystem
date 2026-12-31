namespace Branch.Application.Procurement.PurchaseReceipts.Models;

/// <summary>The quantity that earlier receipts took from one order line, without excess.</summary>
public sealed record ReceivedOrderLine(int RevisionNumber, Guid PurchaseOrderLineId, decimal WithinOrderQuantity);
