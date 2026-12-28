namespace Central.Application.Procurement.PurchaseOrders.DTOs;

/// <summary>One approval of the order, without its lines.</summary>
public sealed record PurchaseOrderRevisionSummaryResponse(
    int RevisionNumber, decimal Subtotal, Guid ApprovedByUserId, DateTime ApprovedAtUtc);
