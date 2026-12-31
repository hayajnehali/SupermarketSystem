namespace Central.Application.Procurement.BranchPurchaseReceipts.Models;

/// <summary>The received quantity of one order line, without excess.</summary>
public sealed record ReceivedOrderQuantity(Guid PurchaseOrderId, Guid PurchaseOrderLineId, decimal Quantity);
