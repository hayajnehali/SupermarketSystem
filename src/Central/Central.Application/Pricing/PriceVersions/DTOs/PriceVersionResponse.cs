using Central.Domain.Pricing.PriceVersions;

namespace Central.Application.Pricing.PriceVersions.DTOs;

/// <summary>A price list with its prices and who prepared, approved and published it.</summary>
public sealed record PriceVersionResponse(
    Guid Id,
    int? VersionNumber,
    PriceVersionStatus Status,
    string CurrencyCode,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    Guid? CreatedByUserId,
    DateTime CreatedAtUtc,
    Guid? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    Guid? PublishedByUserId,
    DateTime? PublishedAtUtc,
    IReadOnlyList<ProductPriceResponse> Prices);
