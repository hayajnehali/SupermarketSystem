namespace Central.Application.Procurement.PurchaseOrders.Requests;

/// <summary>The lines that replace all the lines of an approved order.</summary>
public sealed record PurchaseOrderAmendmentRequest(IReadOnlyList<PurchaseOrderLineRequest> Lines);
