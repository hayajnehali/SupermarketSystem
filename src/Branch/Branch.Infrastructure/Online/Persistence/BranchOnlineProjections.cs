namespace Branch.Infrastructure.Online.Persistence;

/// <summary>
/// يسجّل أمر الشراء المعيّن للفرع مع أرقامه ومبلغاته وحالته كنسخة تشغيلية قراءة من المركز.
/// </summary>
public sealed class BranchOrderProjection
{
    private BranchOrderProjection()
    {
    }

    public Guid OrderId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid BranchId { get; private set; }
    public byte SourceType { get; private set; }
    public byte FulfillmentType { get; private set; }
    public byte OrderStatus { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal DeliveryFeeAmount { get; private set; }
    public decimal LoyaltyRedemptionAmount { get; private set; }
    public decimal FinalAmount { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل بند أمر الشراء مع لقطات المنتج والوحدة والسعر والخصم المعتمدة عند التأكيد.
/// </summary>
public sealed class BranchOrderLineProjection
{
    private BranchOrderLineProjection()
    {
    }

    public Guid OrderLineId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string SKU { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal GrossLineAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetLineAmount { get; private set; }
}

/// <summary>
/// يسجّل حجز المخزون المرتبط بالأمر مع حالته وموعد انتهائه ومفتاح العملية لمنع التكرار.
/// </summary>
public sealed class BranchOrderReservationProjection
{
    private BranchOrderReservationProjection()
    {
    }

    public Guid OrderReservationId { get; private set; }
    public Guid OrderId { get; private set; }
    public byte ReservationStatus { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? PaymentConfirmedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public byte? ReleaseReason { get; private set; }
    public Guid OperationId { get; private set; }
}

/// <summary>
/// يسجّل بيانات التوصيل الدنيا للأمر المعيّن للمعلومة وبيانات الاتصال اللازمة للتسليم أو الاستلام.
/// </summary>
public sealed class BranchOrderDeliveryDetailProjection
{
    private BranchOrderDeliveryDetailProjection()
    {
    }

    public Guid OrderDeliveryDetailId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid? DeliveryCityId { get; private set; }
    public Guid? DeliveryAreaId { get; private set; }
    public string? AddressDetails { get; private set; }
    public string? CustomerContactName { get; private set; }
    public string? CustomerContactPhone { get; private set; }
    public string? DeliveryInstructions { get; private set; }
}
