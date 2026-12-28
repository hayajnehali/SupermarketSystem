namespace Central.Application.Procurement.PurchaseOrders.Requests;

/// <summary>One ordered item; without a price, the current price of the supplier applies.</summary>
public sealed record PurchaseOrderLineRequest(
    Guid ProductId, Guid ProductUnitId, decimal OrderedQuantity, decimal? UnitPurchasePrice = null);
