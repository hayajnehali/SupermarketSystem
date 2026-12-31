using Central.Domain.Pricing.PriceVersions;

namespace Central.Application.Pricing.PriceVersions.DTOs;

/// <summary>A price list in search results. It has a version number after its publication.</summary>
public sealed record PriceVersionSummaryResponse(
    Guid Id,
    int? VersionNumber,
    PriceVersionStatus Status,
    string CurrencyCode,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    int PriceCount,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc);
