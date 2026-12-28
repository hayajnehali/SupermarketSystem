namespace Central.Application.Procurement.PurchaseOrders.Models;

/// <summary>
/// A product unit that can be bought now, with the current price and the product code of the supplier when recorded.
/// </summary>
public sealed record PurchasableUnit(
    Guid ProductId, Guid ProductUnitId, byte QuantityPrecision, decimal? CurrentPrice, string? SupplierProductCode);
