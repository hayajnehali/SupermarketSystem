using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Payments.OnlinePaymentTransactions;

/// <summary>
/// حالات معاملة الدفع الإلكتروني المركزي.
/// </summary>
public enum OnlinePaymentStatus : byte { Initiated = 1, Pending = 2, Confirmed = 3, Failed = 4, Cancelled = 5 }
/// <summary>
/// حالات محاولة الدفع لدى مزود خارجي.
/// </summary>
public enum PaymentAttemptStatus : byte { Created = 1, Pending = 2, Confirmed = 3, Failed = 4, TimedOut = 5 }
/// <summary>
/// صيغة الحمولة المنقحة لحدث مزود دفع.
/// </summary>
public enum PaymentProviderPayloadFormat : byte { Json = 1, Xml = 2, Text = 3 }
/// <summary>
/// نتيجة معالجة حدث مزود الدفع.
/// </summary>
public enum PaymentProviderEventStatus : byte { Received = 1, Processed = 2, Rejected = 3, ReconciliationRequired = 4 }

/// <summary>
/// محاولة إصدار ثابتة ضمن معاملة الدفع نفسها.
/// </summary>
public sealed class PaymentAttempt : EntityBase
{
    private PaymentAttempt() { }
    public int AttemptNumber { get; private set; }
    public Guid ProviderAccountId { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public string? ProviderRequestReference { get; private set; }
    public string? ProviderTransactionReference { get; private set; }
    public PaymentAttemptStatus Status { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    internal static PaymentAttempt Create(int number, Guid account, Guid idempotency, DateTime atUtc)
    { if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number)); if (account == Guid.Empty || idempotency == Guid.Empty) throw new ArgumentException("Account and idempotency identities are required."); EnsureUtc(atUtc); return new() { AttemptNumber = number, ProviderAccountId = account, IdempotencyKey = idempotency, Status = PaymentAttemptStatus.Created, StartedAtUtc = atUtc }; }
    internal void MarkPending() { if (Status != PaymentAttemptStatus.Created) throw new InvalidOperationException("Only a created attempt can become pending."); Status = PaymentAttemptStatus.Pending; }
    internal void Complete(PaymentAttemptStatus status, DateTime atUtc, string? requestRef, string? transactionRef)
    { if (Status is not (PaymentAttemptStatus.Created or PaymentAttemptStatus.Pending)) throw new InvalidOperationException("Attempt already has a final result."); if (status is not (PaymentAttemptStatus.Confirmed or PaymentAttemptStatus.Failed or PaymentAttemptStatus.TimedOut)) throw new ArgumentOutOfRangeException(nameof(status)); EnsureUtc(atUtc); if (atUtc < StartedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); if (requestRef?.Length > 150 || transactionRef?.Length > 150) throw new ArgumentOutOfRangeException(nameof(requestRef)); Status = status; CompletedAtUtc = atUtc; ProviderRequestReference = requestRef; ProviderTransactionReference = transactionRef; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// حدث callback مميز بمعرف الحساب والمزود ومحفوظ بعد التحقق من التوقيع خارج النطاق الدوميني.
/// </summary>
public sealed class PaymentProviderEvent : EntityBase
{
    private PaymentProviderEvent() { }
    public Guid ProviderAccountId { get; private set; }
    public string ProviderEventId { get; private set; } = string.Empty;
    public PaymentProviderPayloadFormat PayloadFormat { get; private set; }
    public string? SanitizedPayload { get; private set; }
    public string AdapterSchemaVersion { get; private set; } = string.Empty;
    public string? ProviderSchemaVersion { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public PaymentProviderEventStatus Status { get; private set; }
    internal static PaymentProviderEvent Create(Guid accountId, string eventId, PaymentProviderPayloadFormat format, string? sanitizedPayload, string adapterVersion, string? providerVersion, DateTime atUtc)
    { if (accountId == Guid.Empty) throw new ArgumentException("Provider account identity is required.", nameof(accountId)); EnsureRequiredText(eventId, 150, nameof(eventId)); if (!Enum.IsDefined(format)) throw new ArgumentOutOfRangeException(nameof(format)); if (sanitizedPayload?.Length > 65536 || (format == PaymentProviderPayloadFormat.Json && sanitizedPayload is not null && !System.Text.Json.JsonDocument.Parse(sanitizedPayload).RootElement.ValueKind.Equals(System.Text.Json.JsonValueKind.Object))) throw new ArgumentException("Sanitized payload must be bounded JSON object when JSON.", nameof(sanitizedPayload)); EnsureRequiredText(adapterVersion, 50, nameof(adapterVersion)); if (providerVersion?.Length > 50) throw new ArgumentOutOfRangeException(nameof(providerVersion)); EnsureUtc(atUtc); return new() { ProviderAccountId = accountId, ProviderEventId = eventId, PayloadFormat = format, SanitizedPayload = sanitizedPayload, AdapterSchemaVersion = adapterVersion, ProviderSchemaVersion = providerVersion, ReceivedAtUtc = atUtc, Status = PaymentProviderEventStatus.Received }; }
    internal void Finish(PaymentProviderEventStatus outcome) { if (Status != PaymentProviderEventStatus.Received) throw new InvalidOperationException("Provider event has already been processed."); if (outcome == PaymentProviderEventStatus.Received || !Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome)); Status = outcome; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// جذر معاملة دفع طلب إلكتروني يملك محاولاتها وأحداث callback ومنع تراجع الحالة النهائية.
/// </summary>
public sealed class OnlinePaymentTransaction : AggregateRoot
{
    private readonly List<PaymentAttempt> _attempts = [];
    private readonly List<PaymentProviderEvent> _events = [];
    private OnlinePaymentTransaction() { }
    public Guid OrderId { get; private set; }
    public Guid ProviderAccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public Guid OperationId { get; private set; }
    public OnlinePaymentStatus Status { get; private set; }
    public IReadOnlyCollection<PaymentAttempt> Attempts => _attempts.AsReadOnly();
    public IReadOnlyCollection<PaymentProviderEvent> Events => _events.AsReadOnly();
    public static OnlinePaymentTransaction Initiate(Guid orderId, Guid accountId, decimal amount, string currency, Guid operationId)
    { if (orderId == Guid.Empty || accountId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Order, provider and operation identities are required."); if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount)); if (currency.Length != 3 || currency.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency requires three ASCII letters.", nameof(currency)); return new() { OrderId = orderId, ProviderAccountId = accountId, Amount = amount, CurrencyCode = currency.ToUpperInvariant(), OperationId = operationId, Status = OnlinePaymentStatus.Initiated }; }
    public PaymentAttempt StartAttempt(Guid idempotencyKey, DateTime atUtc)
    { if (Status is OnlinePaymentStatus.Confirmed or OnlinePaymentStatus.Cancelled) throw new InvalidOperationException("Terminal payment cannot start another attempt."); if (_attempts.Any(x => x.IdempotencyKey == idempotencyKey)) throw new InvalidOperationException("Idempotency key already exists."); if (_attempts.Any(x => x.Status is PaymentAttemptStatus.Created or PaymentAttemptStatus.Pending)) throw new InvalidOperationException("Resolve the prior attempt before retrying."); var item = PaymentAttempt.Create(_attempts.Count + 1, ProviderAccountId, idempotencyKey, atUtc); _attempts.Add(item); Status = OnlinePaymentStatus.Pending; return item; }
    public PaymentProviderEvent ReceiveEvent(string eventId, PaymentProviderPayloadFormat format, string? payload, string adapterVersion, string? providerVersion, DateTime atUtc)
    { if (_events.Any(x => x.ProviderEventId == eventId)) throw new InvalidOperationException("Duplicate provider event."); var result = PaymentProviderEvent.Create(ProviderAccountId, eventId, format, payload, adapterVersion, providerVersion, atUtc); _events.Add(result); return result; }
    public void ApplyOutcome(Guid attemptId, PaymentAttemptStatus outcome, DateTime atUtc, string? requestRef = null, string? transactionRef = null)
    { var attempt = _attempts.SingleOrDefault(x => x.Id == attemptId) ?? throw new ArgumentException("Attempt does not belong to this transaction.", nameof(attemptId)); attempt.Complete(outcome, atUtc, requestRef, transactionRef); if (outcome == PaymentAttemptStatus.Confirmed) Status = OnlinePaymentStatus.Confirmed; else if (_attempts.All(x => x.Status is PaymentAttemptStatus.Failed or PaymentAttemptStatus.TimedOut)) Status = OnlinePaymentStatus.Failed; }
    public void Cancel() { if (Status is OnlinePaymentStatus.Confirmed or OnlinePaymentStatus.Cancelled) throw new InvalidOperationException("Payment cannot be cancelled in its current state."); Status = OnlinePaymentStatus.Cancelled; }
}
