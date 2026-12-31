using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Central.Domain.Pricing.PriceVersions;

public enum PriceVersionStatus : byte { Draft = 1, Approved = 2, Published = 3 }

/// <summary>
/// سعر بيع مطلوب لوحدة منتج قبل أن يصبح جزءاً من قائمة الأسعار.
/// </summary>
public sealed record ProductPriceItem(Guid ProductId, Guid ProductUnitId, decimal UnitPrice);

/// <summary>
/// سعر وحدة منتج ضمن قائمة أسعار؛ يسري في فترة قائمته ولا يتغير بعد اعتمادها.
/// </summary>
public sealed class ProductPrice : EntityBase
{
    /// <summary>The highest price that can be stored.</summary>
    public const decimal MaxPrice = InputChecks.MaxAmount;

    private ProductPrice() { }
    public Guid PriceVersionId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal UnitPrice { get; private set; }

    internal static ProductPrice Create(Guid priceVersionId, ProductPriceItem item)
    {
        InputChecks.EnsureIdentity(item.ProductId, nameof(item.ProductId)); InputChecks.EnsureIdentity(item.ProductUnitId, nameof(item.ProductUnitId));
        if (item.UnitPrice <= 0) throw new InvalidInputException(ValidationMessageKeys.GreaterThan, "The price must be positive.", nameof(item.UnitPrice), 0);
        InputChecks.EnsureValidAmount(item.UnitPrice, nameof(item.UnitPrice));
        return new ProductPrice { PriceVersionId = priceVersionId, ProductId = item.ProductId, ProductUnitId = item.ProductUnitId, UnitPrice = item.UnitPrice };
    }
}

/// <summary>
/// جذر قائمة أسعار البيع المركزية؛ تحوي الأسعار التي تتغير فقط، ولا تتغير بعد اعتمادها، ويكون التصحيح بقائمة جديدة (TD-64).
/// </summary>
public sealed class PriceVersion : AggregateRoot
{
    /// <summary>The most prices in one list, so that a list stays easy to review and to send to the branches.</summary>
    public const int MaxPrices = 1000;

    private readonly List<ProductPrice> _prices = [];
    private PriceVersion() { }
    /// <summary>The order of publication; a list that is not published has none.</summary>
    public int? VersionNumber { get; private set; }
    public PriceVersionStatus Status { get; private set; } = PriceVersionStatus.Draft;
    public string CurrencyCode { get; private set; } = "JOD";
    public DateTime EffectiveFromUtc { get; private set; }
    /// <summary>Without an end the prices apply until a later list replaces them.</summary>
    public DateTime? EffectiveToUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? PublishedByUserId { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public IReadOnlyCollection<ProductPrice> Prices => _prices.AsReadOnly();

    public static PriceVersion Create(DateTime effectiveFromUtc, DateTime? effectiveToUtc, IReadOnlyCollection<ProductPriceItem> items)
    {
        var version = new PriceVersion();
        version.SetPeriod(effectiveFromUtc, effectiveToUtc);
        version.ReplacePrices(items);
        return version;
    }

    /// <summary>Replaces the period and every price of a draft.</summary>
    public void UpdateDraft(DateTime effectiveFromUtc, DateTime? effectiveToUtc, IReadOnlyCollection<ProductPriceItem> items, DateTime changedAtUtc)
    {
        EnsureDraft();
        SetPeriod(effectiveFromUtc, effectiveToUtc);
        ReplacePrices(items);
        // Prices have their own version, so changing this row is what makes an edit conflict with a parallel approval.
        InputChecks.EnsureUtc(changedAtUtc, nameof(changedAtUtc)); UpdatedAtUtc = changedAtUtc;
    }

    public void Approve(Guid actorId, DateTime atUtc)
    {
        EnsureDraft();
        InputChecks.EnsureIdentity(actorId, nameof(actorId)); InputChecks.EnsureUtc(atUtc, nameof(atUtc));
        ApprovedByUserId = actorId; ApprovedAtUtc = atUtc; Status = PriceVersionStatus.Approved;
    }

    /// <summary>
    /// Makes the prices final and visible to the branches. A start that has passed moves to this moment, because a price
    /// never applies to the past.
    /// </summary>
    public void Publish(int versionNumber, Guid actorId, DateTime atUtc)
    {
        if (Status != PriceVersionStatus.Approved)
            throw new RuleViolationException("PriceVersion.NotApproved", "Only an approved price list can be published.");
        ArgumentOutOfRangeException.ThrowIfLessThan(versionNumber, 1);
        InputChecks.EnsureIdentity(actorId, nameof(actorId)); InputChecks.EnsureUtc(atUtc, nameof(atUtc));
        if (EffectiveToUtc <= atUtc)
            throw new RuleViolationException("PriceVersion.PeriodEnded", "The period of this price list is already over.");
        if (EffectiveFromUtc < atUtc) EffectiveFromUtc = atUtc;
        VersionNumber = versionNumber; PublishedByUserId = actorId; PublishedAtUtc = atUtc; Status = PriceVersionStatus.Published;
    }

    private void SetPeriod(DateTime effectiveFromUtc, DateTime? effectiveToUtc)
    {
        InputChecks.EnsureValidPeriod(effectiveFromUtc, effectiveToUtc);
        EffectiveFromUtc = effectiveFromUtc; EffectiveToUtc = effectiveToUtc;
    }

    private void ReplacePrices(IReadOnlyCollection<ProductPriceItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0) throw new InvalidInputException("PriceVersion.PricesRequired", "A price list requires at least one price.", nameof(Prices));
        if (items.Count > MaxPrices) throw new InvalidInputException("PriceVersion.TooManyPrices", $"A price list cannot have more than {MaxPrices} prices.", nameof(Prices), MaxPrices);
        if (items.Select(x => x.ProductUnitId).Distinct().Count() != items.Count)
            throw new InvalidInputException("PriceVersion.DuplicateUnit", "A price list cannot price the same unit twice.", nameof(Prices));
        var prices = items.Select(x => ProductPrice.Create(Id, x)).ToArray();
        _prices.Clear(); _prices.AddRange(prices);
    }

    private void EnsureDraft()
    { if (Status != PriceVersionStatus.Draft) throw new RuleViolationException("PriceVersion.NotDraft", "Only a draft price list can be changed or approved."); }
}
