using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SuspendedSales;

/// <summary>
/// يمثل بنداً محفوظاً داخل سلة POS معلّقة؛ يحتفظ بالمنتج ووحدة البيع والكمية وآخر سعر معروض كمعلومة غير ملزمة.
/// </summary>
public sealed class SuspendedSaleLine : EntityBase
{
    private SuspendedSaleLine()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal? LastDisplayedUnitPrice { get; private set; }
    public DateTime AddedAtUtc { get; private set; }

    /// <summary>
    /// ينشئ بنداً صالحاً لسلة معلّقة دون اعتبار السعر المعروض سعراً معتمداً عند استئناف البيع.
    /// </summary>
    internal static SuspendedSaleLine Create(
        Guid productId,
        Guid productUnitId,
        decimal quantity,
        decimal? lastDisplayedUnitPrice,
        DateTime addedAtUtc)
    {
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(productUnitId, nameof(productUnitId));
        EnsureUtc(addedAtUtc, nameof(addedAtUtc));

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Suspended sale quantity must be positive.");
        if (lastDisplayedUnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(lastDisplayedUnitPrice), "Displayed unit price cannot be negative.");

        return new SuspendedSaleLine
        {
            ProductId = productId,
            ProductUnitId = productUnitId,
            Quantity = quantity,
            LastDisplayedUnitPrice = lastDisplayedUnitPrice,
            AddedAtUtc = addedAtUtc
        };
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}
