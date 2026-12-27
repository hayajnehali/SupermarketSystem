using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.PickupNonCollectionCases;

/// <summary>
/// حالات قضية عدم تحصيل طلب الاستلام.
/// </summary>
public enum PickupNonCollectionStatus : byte { Open = 1, UnderReview = 2, Resolved = 3, Closed = 4 }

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
