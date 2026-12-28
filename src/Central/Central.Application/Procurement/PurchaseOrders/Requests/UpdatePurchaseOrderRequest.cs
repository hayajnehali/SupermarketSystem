namespace Central.Application.Procurement.PurchaseOrders.Requests;

/// <summary>New details of a draft order; the given lines replace all the current ones.</summary>
public sealed record UpdatePurchaseOrderRequest(
    IReadOnlyList<PurchaseOrderLineRequest> Lines, DateOnly? ExpectedDeliveryDate = null, string? Terms = null);
