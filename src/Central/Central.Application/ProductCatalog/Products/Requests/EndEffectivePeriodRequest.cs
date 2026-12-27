namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Input for closing an open effective period.</summary>
public sealed record EndEffectivePeriodRequest(DateTime EffectiveToUtc);
