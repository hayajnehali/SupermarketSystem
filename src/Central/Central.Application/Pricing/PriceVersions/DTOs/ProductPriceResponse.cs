using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Pricing.PriceVersions.DTOs;

/// <summary>One price of a list, beside the price that applies now, so that the change is visible before approval.</summary>
public sealed record ProductPriceResponse(
    Guid ProductId,
    string Sku,
    LocalizedString ProductName,
    Guid ProductUnitId,
    string UnitCode,
    decimal UnitPrice,
    decimal? CurrentPrice);
