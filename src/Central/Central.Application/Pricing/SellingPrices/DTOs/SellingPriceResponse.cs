using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Pricing.SellingPrices.DTOs;

/// <summary>A unit on sale with the price that applies now; without a price it cannot be sold.</summary>
public sealed record SellingPriceResponse(
    Guid ProductId, string Sku, LocalizedString ProductName, Guid ProductUnitId, string UnitCode, decimal? CurrentPrice);
