using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// حالة إتاحة المنتج لفرع خلال فترة زمنية تقررها Central.
/// </summary>
public enum ProductBranchAvailabilityStatus : byte
{
    Permitted = 1,
    NotPermitted = 2
}

/// <summary>
/// فترة إتاحة يملكها المنتج، وتُسقطها Central للفروع دون صلاحية تعديل محلية.
/// </summary>
public sealed class ProductBranchAvailability : EntityBase
{
    private ProductBranchAvailability() { }

    public Guid BranchId { get; private set; }
    public ProductBranchAvailabilityStatus Status { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    internal static ProductBranchAvailability Create(Guid branchId, ProductBranchAvailabilityStatus status,
        DateTime effectiveFromUtc, DateTime? effectiveToUtc, DateTime updatedAtUtc, Guid updatedByUserId)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty.", nameof(branchId));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        Utc(effectiveFromUtc, nameof(effectiveFromUtc));
        if (effectiveToUtc.HasValue) Utc(effectiveToUtc.Value, nameof(effectiveToUtc));
        if (effectiveToUtc.HasValue && effectiveToUtc.Value <= effectiveFromUtc)
            throw new ArgumentOutOfRangeException(nameof(effectiveToUtc), "The end of an availability period is exclusive and must follow its start.");
        Utc(updatedAtUtc, nameof(updatedAtUtc));
        if (updatedAtUtc < effectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(updatedAtUtc));
        if (updatedByUserId == Guid.Empty) throw new ArgumentException("Actor identity cannot be empty.", nameof(updatedByUserId));

        return new ProductBranchAvailability
        {
            BranchId = branchId,
            Status = status,
            EffectiveFromUtc = effectiveFromUtc,
            EffectiveToUtc = effectiveToUtc,
            UpdatedAtUtc = updatedAtUtc,
            UpdatedByUserId = updatedByUserId
        };
    }

    internal bool Overlaps(ProductBranchAvailability other) =>
        EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) &&
        other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);

    private static void Utc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}
