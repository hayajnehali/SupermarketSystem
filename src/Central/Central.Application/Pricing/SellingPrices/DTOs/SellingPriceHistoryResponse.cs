using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Pricing.SellingPrices.DTOs;

/// <summary>One published price of a unit, with its period and the list and user it comes from.</summary>
public sealed record SellingPriceHistoryResponse(
    Guid PriceVersionId,
    int VersionNumber,
    Guid ProductId,
    string Sku,
    LocalizedString ProductName,
    Guid ProductUnitId,
    string UnitCode,
    decimal UnitPrice,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    Guid ApprovedByUserId,
    Guid PublishedByUserId,
    DateTime PublishedAtUtc);
