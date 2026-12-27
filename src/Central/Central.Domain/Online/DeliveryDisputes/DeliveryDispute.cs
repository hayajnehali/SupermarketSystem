using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.DeliveryDisputes;

/// <summary>
/// قرارات معالجة نزاع التسليم.
/// </summary>
public enum DeliveryDisputeDecisionType : byte { Approve = 1, Reject = 2, RequestMoreInformation = 3 }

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
