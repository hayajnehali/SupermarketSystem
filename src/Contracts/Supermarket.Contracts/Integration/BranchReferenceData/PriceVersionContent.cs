namespace Supermarket.Contracts.Integration.BranchReferenceData;

/// <summary>
/// قائمة أسعار نشرها المركز؛ تصل قبل موعد سريانها، ولا تتغير بعد نشرها.
/// </summary>
public sealed record PriceVersionContent(
    Guid PriceVersionId,
    int VersionNumber,
    string CurrencyCode,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    IReadOnlyList<ProductPriceContent> Prices);

/// <summary>The selling price of one unit during the period of its list.</summary>
public sealed record ProductPriceContent(Guid ProductId, Guid ProductUnitId, decimal UnitPrice);
