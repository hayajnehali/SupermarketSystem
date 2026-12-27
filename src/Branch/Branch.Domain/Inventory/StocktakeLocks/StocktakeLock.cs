using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StocktakeLocks;

/// <summary>
/// يمثل قفلاً دائماً لنطاق سطر جرد مركزي محدد؛ يمنع تغيير المخزون المشمول حتى وصول أمر مركزي صحيح بتحريره.
/// </summary>
public sealed class StocktakeLock : AggregateRoot
{
    private StocktakeLock()
    {
    }

    public Guid StocktakeId { get; private set; }
    public Guid StocktakeScopeLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? WarehouseLocationId { get; private set; }
    public DateTime LockedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public bool IsActive => ReleasedAtUtc is null;

    /// <summary>
    /// ينشئ قفلاً لنطاق منتج وموقع اختياري، ولا يسمح بإنشاء قفل دون مرجع جلسة وسطر نطاق مركزيين.
    /// </summary>
    public static StocktakeLock Create(
        Guid stocktakeId,
        Guid stocktakeScopeLineId,
        Guid productId,
        DateTime lockedAtUtc,
        Guid? warehouseLocationId = null)
    {
        EnsureIdentity(stocktakeId, nameof(stocktakeId));
        EnsureIdentity(stocktakeScopeLineId, nameof(stocktakeScopeLineId));
        EnsureIdentity(productId, nameof(productId));
        if (warehouseLocationId == Guid.Empty)
            throw new ArgumentException("Warehouse location ID cannot be empty when provided.", nameof(warehouseLocationId));
        EnsureUtc(lockedAtUtc, nameof(lockedAtUtc));

        return new StocktakeLock
        {
            StocktakeId = stocktakeId,
            StocktakeScopeLineId = stocktakeScopeLineId,
            ProductId = productId,
            WarehouseLocationId = warehouseLocationId,
            LockedAtUtc = lockedAtUtc
        };
    }

    /// <summary>
    /// يحدد ما إذا كان نطاق هذا القفل النشط يتداخل مع نطاق قفل آخر نشط للمنتج نفسه.
    /// الموقع الفارغ يعني نطاق جميع مواقع المنتج، أما الموقع المحدد فيتداخل مع الموقع نفسه فقط.
    /// هذا فحص نطاق Domain مساعد؛ يجب فرض عدم التداخل فعلياً داخل معاملة قاعدة البيانات.
    /// </summary>
    public bool ConflictsWith(StocktakeLock other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!IsActive || !other.IsActive || ProductId != other.ProductId)
            return false;

        return WarehouseLocationId is null
            || other.WarehouseLocationId is null
            || WarehouseLocationId == other.WarehouseLocationId;
    }

    /// <summary>
    /// يحرر القفل بعد التحقق من أمر الإكمال أو الإلغاء المركزي في طبقة التطبيق؛ التكرار لا يغير وقت التحرير الأول.
    /// </summary>
    public void Release(DateTime releasedAtUtc)
    {
        EnsureUtc(releasedAtUtc, nameof(releasedAtUtc));
        if (ReleasedAtUtc is not null)
            return;
        if (releasedAtUtc < LockedAtUtc)
            throw new ArgumentOutOfRangeException(nameof(releasedAtUtc), "A lock cannot be released before it was created.");

        ReleasedAtUtc = releasedAtUtc;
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
