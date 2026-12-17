using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online;

/// <summary>
/// الإجراء المعتمد للبضاعة المتروكة بعد انتهاء مدة استلام الطلب.
/// </summary>
public enum PickupRetentionAction : byte { ReturnToStockAfterInspection = 1, Quarantine = 2, OtherApprovedDisposition = 3 }
/// <summary>
/// حالات قضية عدم تحصيل طلب الاستلام.
/// </summary>
public enum PickupNonCollectionStatus : byte { Open = 1, UnderReview = 2, Resolved = 3, Closed = 4 }
/// <summary>
/// قرارات معالجة نزاع التسليم.
/// </summary>
public enum DeliveryDisputeDecisionType : byte { Approve = 1, Reject = 2, RequestMoreInformation = 3 }

/// <summary>
/// سياسة مركزية لمدة الاحتفاظ بطلب استلام قبل إنشاء قضية عدم التحصيل.
/// </summary>
public sealed class PickupRetentionPolicy : AggregateRoot
{
    private PickupRetentionPolicy() { }
    public int RetentionHours { get; private set; }
    public PickupRetentionAction Action { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    public static PickupRetentionPolicy Create(int hours, PickupRetentionAction action, DateTime from, DateTime? to = null)
    { if (hours <= 0 || hours > 720) throw new ArgumentOutOfRangeException(nameof(hours)); if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action)); Utc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { RetentionHours = hours, Action = action, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    public void Deactivate() { if (!IsActive) throw new InvalidOperationException("Policy is inactive."); IsActive = false; }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// قرار نهائي أو طلب استكمال معلومات لقضية نزاع توصيل.
/// </summary>
public sealed class DeliveryDisputeDecision : EntityBase
{
    private DeliveryDisputeDecision() { }
    public DeliveryDisputeDecisionType Type { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static DeliveryDisputeDecision Create(DeliveryDisputeDecisionType type, string reason, Guid actor, DateTime atUtc)
    { if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { Type = type, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
}

/// <summary>
/// جذر نزاع توصيل مركزي يحتفظ بقرارته ومرجع محاولة التسليم.
/// </summary>
public sealed class DeliveryDispute : AggregateRoot
{
    private readonly List<DeliveryDisputeDecision> _decisions = [];
    private DeliveryDispute() { }
    public Guid OrderId { get; private set; }
    public Guid DeliveryAttemptId { get; private set; }
    public Guid ReportedByEmployeeId { get; private set; }
    public DateTime ReportedAtUtc { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public IReadOnlyCollection<DeliveryDisputeDecision> Decisions => _decisions.AsReadOnly();
    public static DeliveryDispute Report(Guid orderId, Guid attemptId, Guid employeeId, DateTime atUtc, string description)
    { if (orderId == Guid.Empty || attemptId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Order, attempt and employee identities are required."); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(description); if (description.Length > 2000) throw new ArgumentOutOfRangeException(nameof(description)); return new() { OrderId = orderId, DeliveryAttemptId = attemptId, ReportedByEmployeeId = employeeId, ReportedAtUtc = atUtc, Description = description.Trim() }; }
    public DeliveryDisputeDecision Decide(DeliveryDisputeDecisionType type, string reason, Guid actor, DateTime atUtc)
    { if (_decisions.Count > 0 && _decisions[^1].Type != DeliveryDisputeDecisionType.RequestMoreInformation) throw new InvalidOperationException("A final dispute decision is already recorded."); if (atUtc < ReportedAtUtc || (_decisions.Count > 0 && atUtc < _decisions[^1].DecidedAtUtc)) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = DeliveryDisputeDecision.Create(type, reason, actor, atUtc); _decisions.Add(item); return item; }
}

/// <summary>
/// قرار مركزي لمعاملة طلب لم يحضره العميل خلال مهلة الاستلام.
/// </summary>
public sealed class PickupNonCollectionDecision : EntityBase
{
    private PickupNonCollectionDecision() { }
    public bool IsApproved { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static PickupNonCollectionDecision Create(bool approved, string reason, Guid actor, DateTime atUtc) { ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty || atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Valid actor and UTC timestamp are required."); return new() { IsApproved = approved, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
}

/// <summary>
/// جذر قضية عدم تحصيل طلب استلام بعد انقضاء سياسة الاحتفاظ.
/// </summary>
public sealed class PickupNonCollectionCase : AggregateRoot
{
    private PickupNonCollectionCase() { }
    public Guid OrderId { get; private set; }
    public DateTime RetentionExpiredAtUtc { get; private set; }
    public PickupNonCollectionStatus Status { get; private set; }
    public PickupNonCollectionDecision? Decision { get; private set; }
    public static PickupNonCollectionCase Open(Guid orderId, DateTime expiredAtUtc) { if (orderId == Guid.Empty) throw new ArgumentException("Order identity is required.", nameof(orderId)); if (expiredAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(expiredAtUtc)); return new() { OrderId = orderId, RetentionExpiredAtUtc = expiredAtUtc, Status = PickupNonCollectionStatus.Open }; }
    public PickupNonCollectionDecision Decide(bool approve, string reason, Guid actor, DateTime atUtc) { if (Status is PickupNonCollectionStatus.Resolved or PickupNonCollectionStatus.Closed) throw new InvalidOperationException("Case is final."); if (atUtc < RetentionExpiredAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = PickupNonCollectionDecision.Create(approve, reason, actor, atUtc); Decision = item; Status = PickupNonCollectionStatus.Resolved; return item; }
    public void Close() { if (Status != PickupNonCollectionStatus.Resolved) throw new InvalidOperationException("Only a resolved case can close."); Status = PickupNonCollectionStatus.Closed; }
}
