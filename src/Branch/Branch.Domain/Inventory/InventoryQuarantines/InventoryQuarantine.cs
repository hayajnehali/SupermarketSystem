using Branch.Domain.Inventory.InventoryDisposals;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Inventory.InventoryQuarantines;

/// <summary>
/// يمثل كمية محددة من دفعة مخزنية معزولة في موقع معين؛ يدير انتقالها بين العزل والإتاحة للبيع وطلب الإتلاف والإتلاف المكتمل.
/// </summary>
public sealed class InventoryQuarantine : AggregateRoot
{
    private InventoryQuarantine()
    {
    }

    public Guid InventoryBatchId { get; private set; }
    public Guid WarehouseLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public InventoryQuarantineReason Reason { get; private set; }
    public string? ReasonDescription { get; private set; }
    public Guid RecordedByEmployeeId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public InventoryQuarantineStatus Status { get; private set; }

    /// <summary>
    /// ينشئ سجل عزل لكمية موجبة من دفعة وموقع محددين، ويلزم وصفاً إضافياً عند اختيار سبب Other.
    /// </summary>
    public static InventoryQuarantine Create(
        Guid inventoryBatchId,
        Guid warehouseLocationId,
        decimal quantity,
        InventoryQuarantineReason reason,
        Guid recordedByEmployeeId,
        DateTime recordedAtUtc,
        string? reasonDescription = null)
    {
        EnsureIdentity(inventoryBatchId, nameof(inventoryBatchId));
        EnsureIdentity(warehouseLocationId, nameof(warehouseLocationId));
        EnsureIdentity(recordedByEmployeeId, nameof(recordedByEmployeeId));

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quarantine quantity must be positive.");
        if (!Enum.IsDefined(reason))
            throw new ArgumentOutOfRangeException(nameof(reason));
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));

        if (reason == InventoryQuarantineReason.Other && string.IsNullOrWhiteSpace(reasonDescription))
            throw new ArgumentException("A description is required when the quarantine reason is Other.", nameof(reasonDescription));
        if (reasonDescription is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(reasonDescription), "Reason description cannot exceed 500 characters.");

        return new InventoryQuarantine
        {
            InventoryBatchId = inventoryBatchId,
            WarehouseLocationId = warehouseLocationId,
            Quantity = quantity,
            Reason = reason,
            ReasonDescription = reasonDescription,
            RecordedByEmployeeId = recordedByEmployeeId,
            RecordedAtUtc = recordedAtUtc,
            Status = InventoryQuarantineStatus.Active
        };
    }

    /// <summary>
    /// يعيد الكمية المعزولة إلى حالة قابلة للبيع بعد اعتماد نتيجة الفحص في طبقة التطبيق.
    /// </summary>
    public void ReleaseToSellable()
    {
        EnsureStatus(InventoryQuarantineStatus.Active);
        Status = InventoryQuarantineStatus.ReleasedToSellable;
    }

    /// <summary>
    /// يضع سجل العزل تحت طلب إتلاف مركزي، بعد أن تتحقق طبقة التطبيق من صلاحية الطلب وتحجز نطاق الكمية ذرياً.
    /// </summary>
    public void MarkDisposalRequested()
    {
        EnsureStatus(InventoryQuarantineStatus.Active);
        Status = InventoryQuarantineStatus.DisposalRequested;
    }

    /// <summary>
    /// يعيد العزل إلى الحالة النشطة عند وصول قرار مركزي برفض طلب الإتلاف.
    /// </summary>
    public void RejectDisposalRequest()
    {
        EnsureStatus(InventoryQuarantineStatus.DisposalRequested);
        Status = InventoryQuarantineStatus.Active;
    }

    /// <summary>
    /// ينهي طلب الإتلاف بعد وجود سجل تنفيذ مادي معتمد يتضمن هذا العزل؛ تبقى الحالة نشطة إذا بقيت كمية معزولة.
    /// يجب على Application حساب المتبقي من سجلات التنفيذ والأرصدة داخل معاملة الفرع نفسها.
    /// </summary>
    public void CompleteDisposalRequest(InventoryDisposal disposal, decimal remainingQuarantinedQuantity)
    {
        EnsureStatus(InventoryQuarantineStatus.DisposalRequested);
        ArgumentNullException.ThrowIfNull(disposal);

        var disposalLine = disposal.Lines.SingleOrDefault(line =>
            line.InventoryQuarantineId == Id && line.InventoryBatchId == InventoryBatchId)
            ?? throw new InvalidOperationException("The disposal execution must contain this quarantine and its batch.");

        if (remainingQuarantinedQuantity < 0
            || remainingQuarantinedQuantity + disposalLine.DisposedQuantity > Quantity)
            throw new ArgumentOutOfRangeException(nameof(remainingQuarantinedQuantity));

        Status = remainingQuarantinedQuantity == 0
            ? InventoryQuarantineStatus.Disposed
            : InventoryQuarantineStatus.Active;
    }

    private void EnsureStatus(InventoryQuarantineStatus expected)
    {
        if (Status != expected)
            throw new RuleViolationException("InventoryQuarantine.WrongStatus", $"Quarantine must be in {expected} status to perform this operation.");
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

/// <summary>
/// يحدد السبب التشغيلي لعزل كمية من دفعة مخزنية.
/// </summary>
public enum InventoryQuarantineReason : byte
{
    Damaged = 1,
    Expired = 2,
    NearExpiryHold = 3,
    Other = 4
}

/// <summary>
/// يحدد حالة سجل عزل المخزون ودورة طلب الإتلاف المرتبطة به.
/// </summary>
public enum InventoryQuarantineStatus : byte
{
    Active = 1,
    ReleasedToSellable = 2,
    DisposalRequested = 3,
    Disposed = 4
}
