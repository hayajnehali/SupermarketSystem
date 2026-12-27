using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Inventory.StockIncreaseRequestReviews;

/// <summary>
/// أنواع القرار المركزي لطلب زيادة المخزون.
/// </summary>
public enum StockIncreaseRequestDecisionType : byte { Approve = 1, Reject = 2, Adjust = 3 }

/// <summary>
/// قرار متسلسل غير قابل للاستبدال على طلب زيادة مخزون فرعي.
/// </summary>
public sealed class StockIncreaseRequestDecision : EntityBase
{
    private StockIncreaseRequestDecision() { }
    public int Sequence { get; private set; }
    public StockIncreaseRequestDecisionType Decision { get; private set; }
    public decimal? ApprovedQuantity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    internal static StockIncreaseRequestDecision Create(int sequence, StockIncreaseRequestDecisionType decision, decimal requested, decimal? approved, string reason, Guid actor, DateTime atUtc, Guid operationId)
    {
        if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence)); if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        if (decision == StockIncreaseRequestDecisionType.Reject ? approved.HasValue : !approved.HasValue || approved <= 0 || approved > requested) throw new ArgumentOutOfRangeException(nameof(approved));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        if (actor == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Actor and operation identities are required."); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new() { Sequence = sequence, Decision = decision, ApprovedQuantity = approved, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc, OperationId = operationId };
    }
}

/// <summary>
/// جذر المراجعة المركزية لطلب زيادة مخزون مع تاريخ قرارات متتابع.
/// </summary>
public sealed class StockIncreaseRequestReview : AggregateRoot
{
    private readonly List<StockIncreaseRequestDecision> _decisions = [];
    private StockIncreaseRequestReview() { }
    public Guid SourceRequestId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public IReadOnlyCollection<StockIncreaseRequestDecision> Decisions => _decisions.AsReadOnly();
    public static StockIncreaseRequestReview Create(Guid sourceId, decimal requestedQuantity) { if (sourceId == Guid.Empty) throw new ArgumentException("Request identity is required.", nameof(sourceId)); if (requestedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(requestedQuantity)); return new() { SourceRequestId = sourceId, RequestedQuantity = requestedQuantity }; }
    public StockIncreaseRequestDecision RecordDecision(StockIncreaseRequestDecisionType decision, decimal? approvedQuantity, string reason, Guid actor, DateTime atUtc, Guid operationId)
    { if (_decisions.Any(x => x.OperationId == operationId)) throw new InvalidOperationException("Decision operation identity already exists."); if (_decisions.Count > 0 && atUtc < _decisions[^1].DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var result = StockIncreaseRequestDecision.Create(_decisions.Count + 1, decision, RequestedQuantity, approvedQuantity, reason, actor, atUtc, operationId); _decisions.Add(result); return result; }
}
