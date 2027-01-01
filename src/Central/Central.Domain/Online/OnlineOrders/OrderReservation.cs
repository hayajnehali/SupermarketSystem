using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.OnlineOrders;

/// <summary>
/// حالات الحجز المركزي لمخزون طلب إلكتروني.
/// </summary>
public enum OrderReservationStatus : byte { Pending = 1, Accepted = 2, PaymentConfirmed = 3, Released = 4, Expired = 5, Rejected = 6 }
/// <summary>
/// أسباب تحرير حجز طلب إلكتروني.
/// </summary>
public enum OrderReservationReleaseReason : byte { PaymentExpired = 1, Cancelled = 2, FulfillmentConsumed = 3, CentralDecision = 4 }

/// <summary>
/// حجز واحد غير قابل للتكرار لطلب مع مهلة يحددها مصدر الطلب.
/// </summary>
public sealed class OrderReservation : EntityBase
{
    private OrderReservation() { }
    public Guid OrderId { get; private set; }
    public OrderReservationStatus Status { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? PaymentConfirmedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public OrderReservationReleaseReason? ReleaseReason { get; private set; }
    public Guid OperationId { get; private set; }
    internal static OrderReservation Create(Guid orderId, OrderSourceType source, DateTime requestedAt, Guid operationId)
    {
        if (orderId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Order and operation identities are required."); if (!Enum.IsDefined(source)) throw new ArgumentOutOfRangeException(nameof(source)); Utc(requestedAt);
        if (source == OrderSourceType.BranchCreatedPaidPickup) throw new InvalidOperationException("A paid pickup does not require a stock reservation.");
        var duration = source == OrderSourceType.OnlineStore ? TimeSpan.FromMinutes(15) : TimeSpan.FromHours(5);
        return new() { OrderId = orderId, Status = OrderReservationStatus.Pending, RequestedAtUtc = requestedAt, ExpiresAtUtc = requestedAt + duration, OperationId = operationId };
    }
    internal void Accept() { EnsurePending(); Status = OrderReservationStatus.Accepted; }
    internal void ConfirmPayment(DateTime atUtc) { if (Status != OrderReservationStatus.Accepted || atUtc > ExpiresAtUtc) throw new InvalidOperationException("Reservation cannot accept late or unaccepted payment."); Utc(atUtc); PaymentConfirmedAtUtc = atUtc; Status = OrderReservationStatus.PaymentConfirmed; }
    internal void Release(OrderReservationReleaseReason reason, DateTime atUtc) { if (Status is OrderReservationStatus.Released or OrderReservationStatus.Expired or OrderReservationStatus.Rejected or OrderReservationStatus.PaymentConfirmed) throw new InvalidOperationException("Reservation is already final or consumed."); if (!Enum.IsDefined(reason)) throw new ArgumentOutOfRangeException(nameof(reason)); Utc(atUtc); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); ReleasedAtUtc = atUtc; ReleaseReason = reason; Status = reason == OrderReservationReleaseReason.PaymentExpired ? OrderReservationStatus.Expired : OrderReservationStatus.Released; }
    private void EnsurePending() { if (Status != OrderReservationStatus.Pending) throw new InvalidOperationException("Only pending reservation can be accepted."); }
    internal void Expire(DateTime atUtc) { if (atUtc < ExpiresAtUtc) throw new InvalidOperationException("Reservation cannot expire before its deadline."); Release(OrderReservationReleaseReason.PaymentExpired, atUtc); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

