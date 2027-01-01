using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Online.OnlineOrders;

public enum OrderSourceType : byte { OnlineStore = 1, BranchCreatedPaidPickup = 2, BranchCreatedUnpaidPickup = 3 }
public enum OrderFulfillmentType : byte { Delivery = 1, BranchPickup = 2 }
public enum OrderStatus : byte { PendingPayment = 1, Confirmed = 2, Preparing = 3, Ready = 4, OutForDelivery = 5, Delivered = 6, PickupCompleted = 7, Cancelled = 8, Disputed = 9, Closed = 10 }

/// <summary>
/// لقطة بند طلب إلكتروني؛ تحفظ بيانات المنتج والسعر عند التأكيد ولا تعود إلى الكتالوج لاحقاً.
/// </summary>
public sealed class OnlineOrderLine : EntityBase
{
    private OnlineOrderLine() { }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal GrossLineAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetLineAmount { get; private set; }
    internal static OnlineOrderLine Create(Guid productId, Guid unitId, string sku, string name, decimal quantity, decimal unitPrice, decimal gross, decimal discount)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        Required(sku, 60, nameof(sku)); Required(name, 200, nameof(name));
        if (quantity <= 0 || unitPrice < 0 || gross < 0 || discount < 0 || discount > gross) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (decimal.Round(quantity * unitPrice, 3, MidpointRounding.AwayFromZero) != gross)
            throw new ArgumentException("Gross amount must equal quantity multiplied by unit price at three-decimal precision.", nameof(gross));
        return new OnlineOrderLine { ProductId = productId, ProductUnitId = unitId, Sku = sku, ProductName = name,
            Quantity = quantity, UnitPrice = unitPrice, GrossLineAmount = gross, DiscountAmount = discount, NetLineAmount = gross - discount };
    }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
}

/// <summary>
/// سجل انتقال حالة الطلب؛ append-only ويظل منفصلاً عن حالة الدفع.
/// </summary>
public sealed class OrderStatusHistory : EntityBase
{
    private OrderStatusHistory() { }
    public OrderStatus? PreviousStatus { get; private set; }
    public OrderStatus NewStatus { get; private set; }
    public Guid? ChangedByUserId { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public string? ReasonCode { get; private set; }
    public string? Reason { get; private set; }
    public Guid CorrelationId { get; private set; }
    internal static OrderStatusHistory Create(OrderStatus? previous, OrderStatus next, Guid? actor, DateTime atUtc, string? reasonCode, string? reason, Guid correlation)
    {
        if (actor == Guid.Empty || correlation == Guid.Empty) throw new ArgumentException("Optional actor and correlation identities cannot be empty.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (reasonCode?.Length > 50 || reason?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        return new OrderStatusHistory { PreviousStatus = previous, NewStatus = next, ChangedByUserId = actor, ChangedAtUtc = atUtc,
            ReasonCode = reasonCode, Reason = reason, CorrelationId = correlation };
    }
}

/// <summary>
/// جذر الطلب المركزي؛ يدير لقطة البنود ومسار التنفيذ ولا يخلط حالة الطلب بحالة الدفع.
/// </summary>
public sealed class OnlineOrder : AggregateRoot
{
    private readonly List<OnlineOrderLine> _lines = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<OrderNotification> _notifications = [];
    private OnlineOrder() { }
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid BranchId { get; private set; }
    public OrderSourceType SourceType { get; private set; }
    public OrderFulfillmentType FulfillmentType { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.PendingPayment;
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal DeliveryFeeAmount { get; private set; }
    public decimal LoyaltyRedemptionAmount { get; private set; }
    public decimal FinalAmount { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public IReadOnlyCollection<OnlineOrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<OrderStatusHistory> History => _history.AsReadOnly();
    public IReadOnlyCollection<OrderNotification> Notifications => _notifications.AsReadOnly();
    public OrderReservation? Reservation { get; private set; }

    public static OnlineOrder Create(string orderNumber, Guid customerId, Guid branchId, OrderSourceType source, OrderFulfillmentType fulfillment, DateTime createdAtUtc)
    {
        Required(orderNumber, 50, nameof(orderNumber)); Identity(customerId, nameof(customerId)); Identity(branchId, nameof(branchId));
        if (!Enum.IsDefined(source) || !Enum.IsDefined(fulfillment)) throw new ArgumentOutOfRangeException(nameof(source));
        Utc(createdAtUtc, nameof(createdAtUtc));
        var order = new OnlineOrder { OrderNumber = orderNumber, CustomerId = customerId, BranchId = branchId, SourceType = source,
            FulfillmentType = fulfillment, CreatedAtUtc = createdAtUtc };
        order._history.Add(OrderStatusHistory.Create(null, OrderStatus.PendingPayment, null, createdAtUtc, null, null, Guid.NewGuid()));
        return order;
    }
    public void AddLine(Guid productId, Guid unitId, string sku, string productName, decimal quantity, decimal unitPrice, decimal gross, decimal discount)
    {
        EnsurePending(); var line = OnlineOrderLine.Create(productId, unitId, sku, productName, quantity, unitPrice, gross, discount);
        _lines.Add(line); SubtotalAmount += line.GrossLineAmount; DiscountAmount += line.DiscountAmount; Recalculate();
    }
    public void SetCheckoutAmounts(decimal deliveryFee, decimal loyaltyRedemption)
    {
        EnsurePending(); if (deliveryFee < 0 || loyaltyRedemption < 0) throw new ArgumentOutOfRangeException(nameof(deliveryFee));
        DeliveryFeeAmount = deliveryFee; LoyaltyRedemptionAmount = loyaltyRedemption; Recalculate();
    }
    public OrderReservation AddReservation(DateTime requestedAtUtc, Guid operationId)
    {
        if (Reservation is not null) throw new InvalidOperationException("An order can have one reservation only.");
        Reservation = OrderReservation.Create(Id, SourceType, requestedAtUtc, operationId); return Reservation;
    }
    public void AcceptReservation() => RequireReservation().Accept();
    public void ConfirmReservationPayment(DateTime atUtc) => RequireReservation().ConfirmPayment(atUtc);
    public void ReleaseReservation(OrderReservationReleaseReason reason, DateTime atUtc) => RequireReservation().Release(reason, atUtc);
    public void ExpireReservation(DateTime atUtc) => RequireReservation().Expire(atUtc);
    private OrderReservation RequireReservation() => Reservation ?? throw new InvalidOperationException("The order has no reservation.");

    public OrderNotification AddNotification(OrderNotificationType type, OrderNotificationChannel channel, string? subject, string messageReference, DateTime createdAtUtc)
    {
        if (Status == OrderStatus.PendingPayment && type != OrderNotificationType.Cancelled) throw new InvalidOperationException("Unconfirmed orders cannot send fulfillment notifications.");
        if (_notifications.Any(x => x.Type == type && x.Channel == channel)) throw new InvalidOperationException("A notification type/channel pair can be created once per order.");
        var notification = OrderNotification.Create(Id, CustomerId, type, channel, subject, messageReference, createdAtUtc); _notifications.Add(notification); return notification;
    }
    public void Confirm(DateTime confirmedAtUtc, bool customerIsActive)
    {
        EnsurePending(); if (!customerIsActive) throw new InvalidOperationException("Only an active, phone-verified customer can confirm an order.");
        if (_lines.Count == 0) throw new InvalidOperationException("An order must contain at least one line.");
        Utc(confirmedAtUtc, nameof(confirmedAtUtc)); if (confirmedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(confirmedAtUtc));
        ConfirmedAtUtc = confirmedAtUtc; ChangeStatus(OrderStatus.Confirmed, confirmedAtUtc, null, null, Guid.NewGuid());
    }
    public void CancelPendingPayment(DateTime cancelledAtUtc, string reason, Guid correlationId)
    {
        if (Status != OrderStatus.PendingPayment) throw new InvalidOperationException("Only a pending-payment order can be cancelled by expiry.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); Utc(cancelledAtUtc, nameof(cancelledAtUtc));
        ChangeStatus(OrderStatus.Cancelled, cancelledAtUtc, "PaymentExpired", reason, correlationId);
    }
    public void TransitionTo(OrderStatus next, DateTime atUtc, Guid? actorId, string? reasonCode, string? reason, Guid correlationId)
    {
        if (!IsAllowedTransition(Status, next)) throw new InvalidOperationException($"Invalid order transition: {Status} -> {next}.");
        if (next == OrderStatus.OutForDelivery && FulfillmentType != OrderFulfillmentType.Delivery)
            throw new InvalidOperationException("Pickup orders cannot enter delivery.");
        if (next == OrderStatus.PickupCompleted && FulfillmentType != OrderFulfillmentType.BranchPickup)
            throw new InvalidOperationException("Delivery orders cannot enter pickup completion.");
        Utc(atUtc, nameof(atUtc)); ChangeStatus(next, atUtc, reasonCode, reason, correlationId, actorId);
    }
    private void ChangeStatus(OrderStatus next, DateTime atUtc, string? reasonCode, string? reason, Guid correlation, Guid? actor = null)
    {
        if (_history.Count > 0 && atUtc < _history[^1].ChangedAtUtc)
            throw new ArgumentOutOfRangeException(nameof(atUtc), "Order status timestamps must be chronological.");
        _history.Add(OrderStatusHistory.Create(Status == next ? null : Status, next, actor, atUtc, reasonCode, reason, correlation));
        Status = next;
    }
    private static bool IsAllowedTransition(OrderStatus current, OrderStatus next) => (current, next) switch
    {
        (OrderStatus.Confirmed, OrderStatus.Preparing) => true,
        (OrderStatus.Preparing, OrderStatus.Ready) => true,
        (OrderStatus.Ready, OrderStatus.OutForDelivery or OrderStatus.PickupCompleted) => true,
        (OrderStatus.OutForDelivery, OrderStatus.Delivered or OrderStatus.Disputed) => true,
        (OrderStatus.Delivered or OrderStatus.PickupCompleted, OrderStatus.Disputed or OrderStatus.Closed) => true,
        (OrderStatus.Disputed, OrderStatus.Closed) => true,
        _ => false
    };
    private void Recalculate()
    {
        if (LoyaltyRedemptionAmount > SubtotalAmount - DiscountAmount)
            throw new InvalidOperationException("Loyalty redemption cannot exceed the discounted merchandise subtotal.");
        FinalAmount = SubtotalAmount - DiscountAmount + DeliveryFeeAmount - LoyaltyRedemptionAmount;
        if (FinalAmount < 0) throw new InvalidOperationException("Checkout deductions cannot exceed the order subtotal and delivery fee.");
    }
    private void EnsurePending() { if (Status != OrderStatus.PendingPayment) throw new InvalidOperationException("Confirmed order contents and amounts are immutable."); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
