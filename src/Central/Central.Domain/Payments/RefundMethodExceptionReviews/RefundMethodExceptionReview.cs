using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Payments.RefundMethodExceptionReviews;

/// <summary>
/// قرار مركزي لاستثناء وسيلة صرف استرداد نقدي عن وسيلة الدفع الأصلية.
/// </summary>
public sealed class RefundMethodExceptionDecision : EntityBase
{
    private RefundMethodExceptionDecision() { }
    public bool IsApproved { get; private set; }
    public Guid? ApprovedRefundMethodId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static RefundMethodExceptionDecision Create(bool approve, Guid? methodId, string reason, Guid actor, DateTime atUtc)
    { if (approve != methodId.HasValue || methodId == Guid.Empty) throw new ArgumentException("Approved decisions require one refund method; rejected decisions must omit it.", nameof(methodId)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { IsApproved = approve, ApprovedRefundMethodId = methodId, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
}

/// <summary>
/// جذر نسخة مراجعة مركزية لطلب صرف استرداد نقدي استثنائي.
/// </summary>
public sealed class RefundMethodExceptionReview : AggregateRoot
{
    private RefundMethodExceptionReview() { }
    public Guid RefundId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public RefundMethodExceptionDecision? Decision { get; private set; }
    public static RefundMethodExceptionReview Request(Guid refundId, Guid employeeId, DateTime atUtc, string reason)
    { if (refundId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Refund and employee identities are required."); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { RefundId = refundId, RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, Reason = reason.Trim() }; }
    public RefundMethodExceptionDecision Decide(bool approve, Guid? refundMethodId, string reason, Guid actor, DateTime atUtc)
    { if (Decision is not null) throw new InvalidOperationException("A new exception request is required after a final decision."); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var result = RefundMethodExceptionDecision.Create(approve, refundMethodId, reason, actor, atUtc); Decision = result; return result; }
}
