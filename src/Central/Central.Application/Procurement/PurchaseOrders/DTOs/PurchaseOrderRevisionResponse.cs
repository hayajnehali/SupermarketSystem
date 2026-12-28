namespace Central.Application.Procurement.PurchaseOrders.DTOs;

/// <summary>One approval of the order with the lines that were approved.</summary>
public sealed record PurchaseOrderRevisionResponse(
    int RevisionNumber,
    decimal Subtotal,
    Guid ApprovedByUserId,
    DateTime ApprovedAtUtc,
    IReadOnlyList<PurchaseOrderLineResponse> Lines);
