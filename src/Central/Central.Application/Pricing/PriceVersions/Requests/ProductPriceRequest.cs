namespace Central.Application.Pricing.PriceVersions.Requests;

/// <summary>The selling price of one unit of a product.</summary>
public sealed record ProductPriceRequest(Guid ProductId, Guid ProductUnitId, decimal UnitPrice);
