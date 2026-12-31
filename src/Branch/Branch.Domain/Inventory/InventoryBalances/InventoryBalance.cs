using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Inventory.InventoryBalances;

/// <summary>
/// يمثل رصيد دفعة واحدة في موقع تخزين محدد؛ يطبق حدود الكميات المتاحة والمحجوزة والمعزولة وغير المتاحة قبل السماح بأي تغيير.
/// </summary>
public sealed class InventoryBalance : AggregateRoot
{
    private InventoryBalance()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid WarehouseLocationId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal OnHandQuantity { get; private set; }
    public decimal ReservedQuantity { get; private set; }
    public decimal QuarantinedQuantity { get; private set; }
    public decimal OtherUnavailableQuantity { get; private set; }

    /// <summary>
    /// الكمية المتاحة بعد استبعاد الحجوزات والعزل والكميات غير المتاحة الأخرى.
    /// </summary>
    public decimal AvailableQuantity =>
        OnHandQuantity - ReservedQuantity - QuarantinedQuantity - OtherUnavailableQuantity;

    /// <summary>
    /// ينشئ صف رصيد للدفعة والموقع؛ يبدأ صف الرصيد بكميات صفرية حتى تُسجل حركة مخزنية فعلية.
    /// </summary>
    public static InventoryBalance Create(
        Guid productId,
        Guid productUnitId,
        Guid warehouseLocationId,
        Guid inventoryBatchId,
        DateTime updatedAtUtc)
    {
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(productUnitId, nameof(productUnitId));
        EnsureIdentity(warehouseLocationId, nameof(warehouseLocationId));
        EnsureIdentity(inventoryBatchId, nameof(inventoryBatchId));
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));

        return new InventoryBalance
        {
            ProductId = productId,
            ProductUnitId = productUnitId,
            WarehouseLocationId = warehouseLocationId,
            InventoryBatchId = inventoryBatchId,
            UpdatedAtUtc = updatedAtUtc
        };
    }

    /// <summary>
    /// يضيف كمية وصلت فعلياً إلى الموقع ضمن حركة استلام منفصلة في نفس معاملة قاعدة البيانات.
    /// </summary>
    public void Receive(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        OnHandQuantity = checked(OnHandQuantity + quantity);
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يحجز كمية من المتاح دون إنقاص الرصيد الفعلي، ويمنع تجاوز الكمية القابلة للتصرف.
    /// </summary>
    public void Reserve(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAvailable(quantity);
        ReservedQuantity = checked(ReservedQuantity + quantity);
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يحرر كمية سبق حجزها بعد أمر مركزي صحيح، دون تغيير الرصيد الفعلي.
    /// </summary>
    public void ReleaseReservation(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, ReservedQuantity, nameof(quantity), "Released quantity exceeds reserved quantity.");
        ReservedQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يستهلك كمية سبق حجزها عند اكتمال تنفيذ الطلب؛ يخفض الرصيد الفعلي والمحجوز معاً حتى لا تعود الكمية متاحة للبيع.
    /// </summary>
    public void ConsumeReserved(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, ReservedQuantity, nameof(quantity), "Consumed quantity exceeds reserved quantity.");
        EnsureAtMost(quantity, OnHandQuantity, nameof(quantity), "Consumed quantity exceeds on-hand quantity.");

        ReservedQuantity -= quantity;
        OnHandQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يصرف كمية من المخزون الفعلي بشرط أن تكون متاحة وغير محجوزة أو معزولة.
    /// </summary>
    public void Issue(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAvailable(quantity);
        OnHandQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// ينقل كمية من المتاح إلى الكمية المعزولة دون تغيير إجمالي المخزون الفعلي.
    /// </summary>
    public void Quarantine(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAvailable(quantity);
        QuarantinedQuantity = checked(QuarantinedQuantity + quantity);
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يعيد كمية مفحوصة من العزل إلى المخزون المتاح.
    /// </summary>
    public void ReleaseQuarantine(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, QuarantinedQuantity, nameof(quantity), "Released quantity exceeds quarantined quantity.");
        QuarantinedQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يثبت إتلاف كمية سبق عزلها بعد اعتماد Central وتنفيذ الإتلاف فعلياً؛ يخفض الكمية الفعلية والمعزولة معاً.
    /// </summary>
    public void DisposeQuarantined(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, QuarantinedQuantity, nameof(quantity), "Disposed quantity exceeds quarantined quantity.");
        EnsureAtMost(quantity, OnHandQuantity, nameof(quantity), "Disposed quantity exceeds on-hand quantity.");

        QuarantinedQuantity -= quantity;
        OnHandQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يستبعد كمية من المتاح لسبب تشغيلي معتمد دون إنقاص الكمية الفعلية.
    /// </summary>
    public void MarkOtherUnavailable(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAvailable(quantity);
        OtherUnavailableQuantity = checked(OtherUnavailableQuantity + quantity);
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يعيد كمية سبق استبعادها ضمن الكميات غير المتاحة الأخرى إلى المتاح.
    /// </summary>
    public void RestoreOtherAvailable(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, OtherUnavailableQuantity, nameof(quantity), "Restored quantity exceeds unavailable quantity.");
        OtherUnavailableQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يخرج كمية غير متاحة أُعيدت فعلياً إلى المورد، مثل زيادة استلام رفضها المركز؛ يخفض الكمية الفعلية وغير المتاحة معاً.
    /// </summary>
    public void RemoveUnavailableReturnedToSupplier(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAtMost(quantity, OtherUnavailableQuantity, nameof(quantity), "Returned quantity exceeds unavailable quantity.");
        OtherUnavailableQuantity -= quantity;
        OnHandQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يضيف كمية زيادة جرد معتمدة إلى الرصيد الفعلي؛ يجب أن يكون سطر الحركة وربط قرار Central قد تحققا في طبقة التطبيق.
    /// </summary>
    public void ApplyStocktakeIncrease(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        OnHandQuantity = checked(OnHandQuantity + quantity);
        UpdatedAtUtc = occurredAtUtc;
    }

    /// <summary>
    /// يطبق نقص جرد معتمداً بشرط ألا يخفض الرصيد الفعلي عن الكميات المحجوزة أو المعزولة أو غير المتاحة.
    /// </summary>
    public void ApplyStocktakeDecrease(decimal quantity, DateTime occurredAtUtc)
    {
        EnsurePositive(quantity, nameof(quantity));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureAvailable(quantity);
        OnHandQuantity -= quantity;
        UpdatedAtUtc = occurredAtUtc;
    }

    private void EnsureAvailable(decimal quantity)
    {
        if (quantity > AvailableQuantity)
            throw new RuleViolationException("InventoryBalance.NotEnoughAvailable", "Requested quantity exceeds available inventory.", AvailableQuantity);
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsurePositive(decimal value, string parameterName)
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(parameterName, "Quantity must be positive.");
    }

    private static void EnsureAtMost(decimal requested, decimal available, string parameterName, string message)
    {
        if (requested > available)
            throw new InvalidOperationException(message);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}
