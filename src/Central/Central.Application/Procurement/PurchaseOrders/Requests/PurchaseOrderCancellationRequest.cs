namespace Central.Application.Procurement.PurchaseOrders.Requests;

/// <summary>Why the order is cancelled.</summary>
public sealed record PurchaseOrderCancellationRequest(string Reason);
