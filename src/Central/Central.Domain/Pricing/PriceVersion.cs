using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Pricing;

public enum PriceVersionStatus : byte { Draft = 1, Approved = 2, Published = 3, Superseded = 4 }

/// <summary>
/// سعر منتج/وحدة ضمن إصدار أسعار؛ لا يتغير بعد اعتماد الإصدار أو نشره.
/// </summary>
public sealed class ProductPrice : EntityBase
{
    private ProductPrice() { }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid? BranchId { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal UnitPrice { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    internal static ProductPrice Create(Guid productId, Guid unitId, Guid? branchId, string currency, decimal price, DateTime fromUtc, DateTime? toUtc)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty || branchId == Guid.Empty) throw new ArgumentException("Product, unit and optional branch identities must be valid.");
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        if (currency.Length != 3 || currency.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency code must contain three ASCII letters.", nameof(currency));
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
        Utc(fromUtc, nameof(fromUtc)); if (toUtc.HasValue) { Utc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
        return new ProductPrice { ProductId = productId, ProductUnitId = unitId, BranchId = branchId, CurrencyCode = currency.ToUpperInvariant(),
            UnitPrice = price, EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// جذر إصدار الأسعار المركزي؛ ينشر لقطة غير قابلة للتعديل ويجعل التصحيح بإصدار جديد.
/// </summary>
public sealed class PriceVersion : AggregateRoot
{
    private readonly List<ProductPrice> _prices = [];
    private PriceVersion() { }
    public long VersionNumber { get; private set; }
    public PriceVersionStatus Status { get; private set; } = PriceVersionStatus.Draft;
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public IReadOnlyCollection<ProductPrice> Prices => _prices.AsReadOnly();

    public static PriceVersion Create(long versionNumber, DateTime effectiveFromUtc, DateTime? effectiveToUtc, Guid createdByUserId, DateTime createdAtUtc)
    {
        if (versionNumber <= 0) throw new ArgumentOutOfRangeException(nameof(versionNumber));
        Utc(effectiveFromUtc, nameof(effectiveFromUtc)); Utc(createdAtUtc, nameof(createdAtUtc));
        if (effectiveToUtc.HasValue) { Utc(effectiveToUtc.Value, nameof(effectiveToUtc)); if (effectiveToUtc <= effectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(effectiveToUtc)); }
        Identity(createdByUserId, nameof(createdByUserId));
        return new PriceVersion { VersionNumber = versionNumber, EffectiveFromUtc = effectiveFromUtc, EffectiveToUtc = effectiveToUtc,
            CreatedByUserId = createdByUserId, CreatedAtUtc = createdAtUtc };
    }
    public void AddPrice(Guid productId, Guid productUnitId, Guid? branchId, string currency, decimal price, DateTime fromUtc, DateTime? toUtc)
    {
        EnsureDraft();
        if (_prices.Any(x => x.ProductId == productId && x.ProductUnitId == productUnitId && x.BranchId == branchId))
            throw new InvalidOperationException("A price version cannot contain duplicate product/unit/branch entries.");
        if (fromUtc < EffectiveFromUtc || (EffectiveToUtc.HasValue && (fromUtc >= EffectiveToUtc.Value || !toUtc.HasValue || toUtc > EffectiveToUtc.Value)))
            throw new ArgumentOutOfRangeException(nameof(fromUtc), "Price validity must be contained in the version validity.");
        _prices.Add(ProductPrice.Create(productId, productUnitId, branchId, currency, price, fromUtc, toUtc));
    }
    public void Approve(Guid actorId, DateTime atUtc)
    {
        EnsureDraft(); if (_prices.Count == 0) throw new InvalidOperationException("A price version requires at least one price.");
        Identity(actorId, nameof(actorId)); Utc(atUtc, nameof(atUtc));
        ApprovedByUserId = actorId; ApprovedAtUtc = atUtc; Status = PriceVersionStatus.Approved;
    }
    public void Publish(DateTime atUtc)
    {
        if (Status != PriceVersionStatus.Approved) throw new InvalidOperationException("Only an approved price version can be published.");
        Utc(atUtc, nameof(atUtc)); if (ApprovedAtUtc > atUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        PublishedAtUtc = atUtc; Status = PriceVersionStatus.Published;
    }
    public void Supersede()
    {
        if (Status != PriceVersionStatus.Published) throw new InvalidOperationException("Only a published price version can be superseded.");
        Status = PriceVersionStatus.Superseded;
    }
    private void EnsureDraft() { if (Status != PriceVersionStatus.Draft) throw new InvalidOperationException("Approved price-version snapshots are immutable."); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
