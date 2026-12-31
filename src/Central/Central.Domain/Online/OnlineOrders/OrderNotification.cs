using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.OnlineOrders;

/// <summary>
/// أنواع رسائل متابعة الطلب للعميل.
/// </summary>
public enum OrderNotificationType : byte { OrderConfirmed = 1, Preparing = 2, ReadyForPickup = 3, OutForDelivery = 4, Delivered = 5, PickupCompleted = 6, Cancelled = 7 }
/// <summary>
/// قنوات إرسال إشعار الطلب المسموح بها.
/// </summary>
public enum OrderNotificationChannel : byte { Website = 1, Email = 2 }
/// <summary>
/// حالة تسليم إشعار الطلب.
/// </summary>
public enum OrderNotificationStatus : byte { Pending = 1, Sent = 2, Failed = 3 }

/// <summary>
/// محاولة إرسال واحدة لإشعار عميل مرتبطة بتسلسل المحاولات.
/// </summary>
public sealed class NotificationDeliveryAttempt : EntityBase
{
    private NotificationDeliveryAttempt() { }
    public int AttemptNumber { get; private set; }
    public DateTime AttemptedAtUtc { get; private set; }
    public OrderNotificationStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReason { get; private set; }
    internal static NotificationDeliveryAttempt Create(int number, DateTime atUtc, OrderNotificationStatus status, string? provider, string? failure)
    { if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number)); if (status is not (OrderNotificationStatus.Sent or OrderNotificationStatus.Failed)) throw new ArgumentOutOfRangeException(nameof(status)); EnsureUtc(atUtc); if (provider?.Length > 150 || failure?.Length > 500) throw new ArgumentOutOfRangeException(nameof(provider)); if (status == OrderNotificationStatus.Failed && string.IsNullOrWhiteSpace(failure)) throw new ArgumentException("Failure reason is required.", nameof(failure)); return new() { AttemptNumber = number, AttemptedAtUtc = atUtc, Status = status, ProviderReference = provider, FailureReason = failure }; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// إشعار ثابت لنوع وقناة ورسالة طلب إلكتروني مع محاولات التسليم.
/// </summary>
public sealed class OrderNotification : EntityBase
{
    private readonly List<NotificationDeliveryAttempt> _attempts = [];
    private OrderNotification() { }
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderNotificationType Type { get; private set; }
    public OrderNotificationChannel Channel { get; private set; }
    public string? Subject { get; private set; }
    public string MessageReference { get; private set; } = string.Empty;
    public OrderNotificationStatus Status { get; private set; }
    public IReadOnlyCollection<NotificationDeliveryAttempt> Attempts => _attempts.AsReadOnly();
    internal static OrderNotification Create(Guid orderId, Guid customerId, OrderNotificationType type, OrderNotificationChannel channel, string? subject, string message, DateTime atUtc)
    { if (orderId == Guid.Empty || customerId == Guid.Empty) throw new ArgumentException("Order and customer identities are required."); if (!Enum.IsDefined(type) || !Enum.IsDefined(channel)) throw new ArgumentOutOfRangeException(nameof(type)); if (subject?.Length > 200) throw new ArgumentOutOfRangeException(nameof(subject)); EnsureRequiredText(message, 300, nameof(message)); EnsureUtc(atUtc); return new() { OrderId = orderId, CustomerId = customerId, Type = type, Channel = channel, Subject = subject, MessageReference = message, CreatedAtUtc = atUtc, Status = OrderNotificationStatus.Pending }; }
    internal void RecordAttempt(DateTime atUtc, OrderNotificationStatus status, string? provider, string? failure) { if (Status is OrderNotificationStatus.Sent) throw new InvalidOperationException("Successful notification is final."); var attempt = NotificationDeliveryAttempt.Create(_attempts.Count + 1, atUtc, status, provider, failure); _attempts.Add(attempt); Status = status; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
