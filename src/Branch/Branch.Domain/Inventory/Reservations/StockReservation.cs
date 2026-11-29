using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Reservations;

/// <summary>
/// يمثل حجز مخزون لسطر طلب إلكتروني واحد؛ يدير قبول الحجز وتخصيصه لدفعات ومواقع محددة ثم تحريره أو استهلاكه بصورة متسقة.
/// </summary>
public sealed class StockReservation : AggregateRoot
{
    private readonly List<StockReservationAllocation> _allocations = [];

    private StockReservation()
    {
    }

    public Guid OnlineOrderReservationId { get; private set; }
    public Guid OnlineOrderId { get; private set; }
    public Guid OnlineOrderLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal Quantity { get; private set; }
    public StockReservationStatus Status { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public StockReservationReleaseReason? ReleaseReason { get; private set; }
    public Guid OperationId { get; private set; }
    public IReadOnlyCollection<StockReservationAllocation> Allocations => _allocations.AsReadOnly();

    /// <summary>
    /// ينشئ طلب حجز Pending مرتبطاً بسطر طلب مركزي وبهوية تشغيل ثابتة لمنع تكرار أثر العملية.
    /// </summary>
    public static StockReservation CreatePending(
        Guid onlineOrderReservationId,
        Guid onlineOrderId,
        Guid onlineOrderLineId,
        Guid productId,
        Guid productUnitId,
        decimal quantity,
        DateTime requestedAtUtc,
        Guid operationId)
    {
        EnsureIdentity(onlineOrderReservationId, nameof(onlineOrderReservationId));
        EnsureIdentity(onlineOrderId, nameof(onlineOrderId));
        EnsureIdentity(onlineOrderLineId, nameof(onlineOrderLineId));
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(productUnitId, nameof(productUnitId));
        EnsureIdentity(operationId, nameof(operationId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Reservation quantity must be positive.");
        EnsureUtc(requestedAtUtc, nameof(requestedAtUtc));

        return new StockReservation
        {
            OnlineOrderReservationId = onlineOrderReservationId,
            OnlineOrderId = onlineOrderId,
            OnlineOrderLineId = onlineOrderLineId,
            ProductId = productId,
            ProductUnitId = productUnitId,
            Quantity = quantity,
            RequestedAtUtc = requestedAtUtc,
            OperationId = operationId,
            Status = StockReservationStatus.Pending
        };
    }

    /// <summary>
    /// يقبل الحجز بعد تخصيص كامل كميته على دفعات ومواقع فعلية؛ لا يقبل تخصيصاً جزئياً أو فارغاً.
    /// </summary>
    public void Accept(IEnumerable<StockReservationAllocationInput> allocations, DateTime acceptedAtUtc)
    {
        EnsurePending();
        ArgumentNullException.ThrowIfNull(allocations);
        EnsureUtc(acceptedAtUtc, nameof(acceptedAtUtc));

        var items = allocations.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("An accepted reservation must have allocations.", nameof(allocations));

        var total = items.Sum(x => x.AllocatedQuantity);
        if (total != Quantity)
            throw new InvalidOperationException("The sum of reservation allocations must equal the reservation quantity.");

        if (items.Any(x => x.ProductId != ProductId || x.ProductUnitId != ProductUnitId))
            throw new InvalidOperationException("Reservation allocations must match the reserved product and unit.");

        if (items.Select(x => (x.InventoryBatchId, x.WarehouseLocationId)).Distinct().Count() != items.Length)
            throw new InvalidOperationException("Duplicate batch/location allocations are not allowed.");

        _allocations.AddRange(items.Select(StockReservationAllocation.Create));
        AcceptedAtUtc = acceptedAtUtc;
        Status = StockReservationStatus.Accepted;
    }

    /// <summary>
    /// يرفض طلباً لم يُقبل بعد مع الاحتفاظ بسجل الطلب الأصلي.
    /// </summary>
    public void Reject()
    {
        EnsurePending();
        Status = StockReservationStatus.Rejected;
    }

    /// <summary>
    /// يحرر الحجز المقبول بعد أمر مركزي صالح؛ لا يستخدم مؤقتاً محلياً لانتهاء مهلة الدفع.
    /// </summary>
    public void Release(StockReservationReleaseReason reason, DateTime releasedAtUtc)
    {
        if (Status != StockReservationStatus.Accepted)
            throw new InvalidOperationException("Only an accepted reservation can be released.");
        if (!Enum.IsDefined(reason))
            throw new ArgumentOutOfRangeException(nameof(reason));
        EnsureUtc(releasedAtUtc, nameof(releasedAtUtc));

        if (reason == StockReservationReleaseReason.FulfillmentComplete)
        {
            Consume(releasedAtUtc);
            return;
        }

        ReleaseReason = reason;
        ReleasedAtUtc = releasedAtUtc;
        Status = reason == StockReservationReleaseReason.PaymentExpired
            ? StockReservationStatus.Expired
            : StockReservationStatus.Released;
    }

    /// <summary>
    /// يثبت استهلاك الحجز عند اكتمال تنفيذ الطلب ويحفظ سبب وتوقيت الإنهاء دون إعادة إتاحة الكمية المحجوزة.
    /// </summary>
    public void Consume(DateTime consumedAtUtc)
    {
        if (Status != StockReservationStatus.Accepted)
            throw new InvalidOperationException("Only an accepted reservation can be consumed.");
        EnsureUtc(consumedAtUtc, nameof(consumedAtUtc));

        ReleaseReason = StockReservationReleaseReason.FulfillmentComplete;
        ReleasedAtUtc = consumedAtUtc;
        Status = StockReservationStatus.Consumed;
    }

    private void EnsurePending()
    {
        if (Status != StockReservationStatus.Pending)
            throw new InvalidOperationException("Only a pending reservation can change to this state.");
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
/// يحمل بيانات تخصيص كمية الحجز لدفعة وموقع محددين قبل اعتماد الحجز.
/// </summary>
public sealed record StockReservationAllocationInput(
    Guid ProductId,
    Guid ProductUnitId,
    Guid InventoryBatchId,
    Guid WarehouseLocationId,
    decimal AllocatedQuantity);

/// <summary>
/// يمثل جزءاً من كمية الحجز مخصصاً لدفعة وموقع محددين، ويُدار حصراً من خلال StockReservation.
/// </summary>
public sealed class StockReservationAllocation : EntityBase
{
    private StockReservationAllocation()
    {
    }

    public Guid InventoryBatchId { get; private set; }
    public Guid WarehouseLocationId { get; private set; }
    public decimal AllocatedQuantity { get; private set; }

    internal static StockReservationAllocation Create(StockReservationAllocationInput input)
    {
        if (input.ProductId == Guid.Empty || input.ProductUnitId == Guid.Empty
            || input.InventoryBatchId == Guid.Empty || input.WarehouseLocationId == Guid.Empty)
            throw new ArgumentException("Allocation identifiers cannot be empty.", nameof(input));
        if (input.AllocatedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Allocated quantity must be positive.");

        return new StockReservationAllocation
        {
            InventoryBatchId = input.InventoryBatchId,
            WarehouseLocationId = input.WarehouseLocationId,
            AllocatedQuantity = input.AllocatedQuantity
        };
    }
}
