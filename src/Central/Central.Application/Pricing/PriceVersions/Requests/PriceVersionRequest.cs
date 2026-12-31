namespace Central.Application.Pricing.PriceVersions.Requests;

/// <summary>
/// A draft price list. It holds only the prices that change; for an existing draft it replaces the period and all its prices.
/// </summary>
public sealed record PriceVersionRequest(
    DateTime EffectiveFromUtc, IReadOnlyList<ProductPriceRequest> Prices, DateTime? EffectiveToUtc = null);
