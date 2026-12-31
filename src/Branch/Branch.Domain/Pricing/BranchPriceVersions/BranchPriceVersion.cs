using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pricing.BranchPriceVersions;

/// <summary>
/// رأس قائمة الأسعار كما نشرها المركز.
/// </summary>
public sealed record BranchPriceVersionDetails(int VersionNumber, string CurrencyCode, DateTime EffectiveFromUtc, DateTime? EffectiveToUtc);

/// <summary>
/// سعر وحدة يصل مع قائمة الأسعار.
/// </summary>
public sealed record BranchProductPriceItem(Guid ProductId, Guid ProductUnitId, decimal UnitPrice);

/// <summary>
/// سعر بيع وحدة منتج في نسخة الفرع؛ يسري في فترة قائمته.
/// </summary>
public sealed class BranchProductPrice : EntityBase
{
    private BranchProductPrice() { }
    public Guid BranchPriceVersionId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal UnitPrice { get; private set; }

    internal static BranchProductPrice Create(Guid branchPriceVersionId, BranchProductPriceItem item)
    {
        if (item.ProductId == Guid.Empty || item.ProductUnitId == Guid.Empty)
            throw new ArgumentException("The product and unit identities are required.", nameof(item));
        if (item.UnitPrice <= 0) throw new ArgumentOutOfRangeException(nameof(item), "The price must be positive.");
        return new BranchProductPrice { BranchPriceVersionId = branchPriceVersionId, ProductId = item.ProductId, ProductUnitId = item.ProductUnitId, UnitPrice = item.UnitPrice };
    }
}

/// <summary>
/// جذر نسخة الفرع من قائمة أسعار منشورة؛ لا تتغير بعد وصولها، وتصل قبل موعد سريانها فيعمل السعر الجديد دون إنترنت (TD-64).
/// </summary>
public sealed class BranchPriceVersion : AggregateRoot
{
    private readonly List<BranchProductPrice> _prices = [];
    private BranchPriceVersion() { }
    /// <summary>The identity of the price list in Central.</summary>
    public Guid PriceVersionId { get; private set; }
    public int VersionNumber { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public IReadOnlyCollection<BranchProductPrice> Prices => _prices.AsReadOnly();

    public static BranchPriceVersion CreateFromCentral(Guid priceVersionId, BranchPriceVersionDetails details, IReadOnlyCollection<BranchProductPriceItem> items)
    {
        if (priceVersionId == Guid.Empty) throw new ArgumentException("The price list identity cannot be empty.", nameof(priceVersionId));
        ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(details.VersionNumber, 1); ArgumentException.ThrowIfNullOrWhiteSpace(details.CurrencyCode);
        if (details.EffectiveFromUtc.Kind != DateTimeKind.Utc || details.EffectiveToUtc is { Kind: not DateTimeKind.Utc })
            throw new ArgumentException("The period must be in UTC.", nameof(details));
        if (details.EffectiveToUtc <= details.EffectiveFromUtc) throw new ArgumentException("The end must be later than the start.", nameof(details));
        if (items.Count == 0) throw new ArgumentException("A price list has at least one price.", nameof(items));
        if (items.Select(x => x.ProductUnitId).Distinct().Count() != items.Count) throw new ArgumentException("A unit appears twice.", nameof(items));
        var version = new BranchPriceVersion { PriceVersionId = priceVersionId, VersionNumber = details.VersionNumber, CurrencyCode = details.CurrencyCode,
            EffectiveFromUtc = details.EffectiveFromUtc, EffectiveToUtc = details.EffectiveToUtc };
        version._prices.AddRange(items.Select(x => BranchProductPrice.Create(version.Id, x)));
        return version;
    }
}
