namespace Central.Application.Procurement.PurchaseOrders.Requests;

/// <summary>Input for a draft order to one supplier for one receiving branch; the system gives it its number.</summary>
public sealed record CreatePurchaseOrderRequest(
    Guid SupplierId,
    Guid BranchId,
    DateOnly OrderDate,
    IReadOnlyList<PurchaseOrderLineRequest> Lines,
    DateOnly? ExpectedDeliveryDate = null,
    string? Terms = null);
