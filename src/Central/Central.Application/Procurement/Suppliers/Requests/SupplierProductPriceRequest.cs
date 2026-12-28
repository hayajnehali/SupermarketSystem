namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>Input for a dated purchase price; without an end, it applies until it is ended.</summary>
public sealed record SupplierProductPriceRequest(
    Guid ProductUnitId, decimal UnitPurchasePrice, DateTime EffectiveFromUtc, DateTime? EffectiveToUtc = null);
