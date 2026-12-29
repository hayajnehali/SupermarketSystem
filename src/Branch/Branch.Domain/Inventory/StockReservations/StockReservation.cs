using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StockReservations;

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
    public Guid RequestedProductUnitId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public decimal BaseUnitConversionFactorSnapshot { get; private set; }
    public DateTime? ConversionEffectiveFromUtc { get; private set; }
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
        Guid inventoryBaseProductUnitId,
        Guid requestedProductUnitId,
        decimal requestedQuantity,
        decimal baseUnitConversionFactorSnapshot,
        DateTime? conversionEffectiveFromUtc,
        DateTime requestedAtUtc,
        Guid operationId)
    {
        EnsureIdentity(onlineOrderReservationId, nameof(onlineOrderReservationId));
        EnsureIdentity(onlineOrderId, nameof(onlineOrderId));
        EnsureIdentity(onlineOrderLineId, nameof(onlineOrderLineId));
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(inventoryBaseProductUnitId, nameof(inventoryBaseProductUnitId));
        EnsureIdentity(requestedProductUnitId, nameof(requestedProductUnitId));
        EnsureIdentity(operationId, nameof(operationId));

        if (requestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedQuantity), "Requested quantity must be positive.");
        if (baseUnitConversionFactorSnapshot <= 0)
            throw new ArgumentOutOfRangeException(nameof(baseUnitConversionFactorSnapshot), "Conversion factor must be positive.");

        EnsureUtc(requestedAtUtc, nameof(requestedAtUtc));

        if (requestedProductUnitId == inventoryBaseProductUnitId)
        {
            if (baseUnitConversionFactorSnapshot != 1m || conversionEffectiveFromUtc is not null)
                throw new ArgumentException("A base-unit request must use a factor of one and no conversion effective timestamp.",
                    nameof(baseUnitConversionFactorSnapshot));
        }
        else
        {
            if (conversionEffectiveFromUtc is null)
                throw new ArgumentException("A non-base selling unit requires an effective conversion snapshot.",
                    nameof(conversionEffectiveFromUtc));
            EnsureUtc(conversionEffectiveFromUtc.Value, nameof(conversionEffectiveFromUtc));
            if (conversionEffectiveFromUtc.Value > requestedAtUtc)
                throw new ArgumentException("The unit conversion must be effective at the reservation request time.",
                    nameof(conversionEffectiveFromUtc));
        }

        var baseUnitQuantity = decimal.Round(
            checked(requestedQuantity * baseUnitConversionFactorSnapshot),
            3,
            MidpointRounding.AwayFromZero);
        if (baseUnitQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedQuantity), "Converted base-unit quantity must be positive.");

        return new StockReservation
        {
            OnlineOrderReservationId = onlineOrderReservationId,
            OnlineOrderId = onlineOrderId,
            OnlineOrderLineId = onlineOrderLineId,
            ProductId = productId,
            ProductUnitId = inventoryBaseProductUnitId,
            RequestedProductUnitId = requestedProductUnitId,
            RequestedQuantity = requestedQuantity,
            BaseUnitConversionFactorSnapshot = baseUnitConversionFactorSnapshot,
            ConversionEffectiveFromUtc = conversionEffectiveFromUtc,
            Quantity = baseUnitQuantity,
            RequestedAtUtc = requestedAtUtc,
            OperationId = operationId,
            Status = StockReservationStatus.Pending
        };
    }

    /// <summary>
    /// يقبل الحجز بعد التحقق من الدفعات والمستودعات ومواقع التخزين الفعلية، ومن صلاحيتها للبيع في تاريخ الفرع المحلي.
    /// يجب على Application تحميل هذه الكيانات والتحقق من الأرصدة والتخصيصات داخل معاملة الفرع نفسها.
    /// </summary>
    public void Accept(
        IEnumerable<StockReservationAllocationInput> allocations,
        DateTime acceptedAtUtc,
        DateOnly branchLocalBusinessDate)
    {
        EnsurePending();
        ArgumentNullException.ThrowIfNull(allocations);
        EnsureUtc(acceptedAtUtc, nameof(acceptedAtUtc));

        var items = allocations.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("An accepted reservation must have allocations.", nameof(allocations));

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(item.Batch);
            ArgumentNullException.ThrowIfNull(item.Warehouse);
            ArgumentNullException.ThrowIfNull(item.Location);

            if (item.AllocatedQuantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(allocations), "Allocated quantity must be positive.");

            if (item.Batch.ProductId != ProductId || item.Batch.ProductUnitId != ProductUnitId)
                throw new InvalidOperationException("The actual inventory batch must match the reserved product and unit.");

            if (!item.Batch.CanBeIssuedOn(branchLocalBusinessDate))
                throw new InvalidOperationException("The inventory batch is not eligible for reservation.");

            if (!item.Warehouse.IsActive
                || item.Location.WarehouseId != item.Warehouse.Id
                || item.Warehouse.Locations.All(location => location.Id != item.Location.Id))
                throw new InvalidOperationException("The allocation location must belong to an active warehouse.");

            if (!item.Location.IsActive || !item.Location.IsSellableLocation)
                throw new InvalidOperationException("Reservations require an active sellable warehouse location.");

            if (item.Batch.WarehouseId != item.Warehouse.Id)
                throw new InvalidOperationException("The inventory batch and allocation location must belong to the same warehouse.");
        }

        var total = items.Sum(x => x.AllocatedQuantity);
        if (total != Quantity)
            throw new InvalidOperationException("The sum of reservation allocations must equal the reservation quantity.");

        if (items.Select(x => (x.Batch.Id, x.Location.Id)).Distinct().Count() != items.Length)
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
/// يحمل مراجع الكيانات الفعلية التي يخصص إليها الحجز، وليس هويات يرسلها المستدعي دون تحقق.
/// </summary>
public sealed record StockReservationAllocationInput(
    InventoryBatch Batch,
    Warehouse Warehouse,
    WarehouseLocation Location,
    decimal AllocatedQuantity);

