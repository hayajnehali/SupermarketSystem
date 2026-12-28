namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>When an open purchase price stops applying.</summary>
public sealed record EndSupplierProductPriceRequest(DateTime EffectiveToUtc);
