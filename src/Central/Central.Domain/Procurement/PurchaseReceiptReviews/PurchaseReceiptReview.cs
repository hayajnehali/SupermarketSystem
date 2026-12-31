using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Procurement.PurchaseReceiptReviews;

/// <summary>
/// أنواع قرارات مراجعة استلام المشتريات.
/// </summary>
public enum PurchaseReceiptDecisionType : byte { ExceptionalReceipt = 1, ExcessQuantity = 2, ReceivingDifference = 3 }
/// <summary>
/// نتيجة القرار المركزي على سطر استلام.
/// </summary>
public enum PurchaseReceiptLineDecisionKind : byte { Approve = 1, Reject = 2 }

/// <summary>
/// قرار مركزي ثابت لاستلام مشتريات مع قرارات الكميات لكل سطر.
/// </summary>
public sealed class PurchaseReceiptDecision : EntityBase
{
    private readonly List<PurchaseReceiptDecisionLine> _lines = [];
    private PurchaseReceiptDecision() { }
    public Guid PurchaseReceiptReviewId { get; private set; }
    public PurchaseReceiptDecisionType Type { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public IReadOnlyCollection<PurchaseReceiptDecisionLine> Lines => _lines.AsReadOnly();
    internal static PurchaseReceiptDecision Create(Guid reviewId, PurchaseReceiptDecisionType type, string reason, Guid actor, DateTime atUtc,
        IEnumerable<(Guid LineId, decimal ApprovedExcess, PurchaseReceiptLineDecisionKind Decision, string? Reason)> lines)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); ArgumentNullException.ThrowIfNull(lines);
        var materialized = lines.ToArray(); if (materialized.Length == 0 || materialized.Select(x => x.LineId).Distinct().Count() != materialized.Length) throw new ArgumentException("Decision requires unique receipt lines.", nameof(lines));
        var result = new PurchaseReceiptDecision { PurchaseReceiptReviewId = reviewId, Type = type, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc };
        foreach (var line in materialized) result._lines.Add(PurchaseReceiptDecisionLine.Create(result.Id, line.LineId, line.ApprovedExcess, line.Decision, line.Reason)); return result;
    }
}

/// <summary>
/// قرار كمية معتمد أو مرفوض لسطر استلام واحد.
/// </summary>
public sealed class PurchaseReceiptDecisionLine : EntityBase
{
    private PurchaseReceiptDecisionLine() { }
    public Guid PurchaseReceiptDecisionId { get; private set; }
    public Guid PurchaseReceiptLineId { get; private set; }
    public decimal ApprovedExcessQuantity { get; private set; }
    public PurchaseReceiptLineDecisionKind Decision { get; private set; }
    public string? Reason { get; private set; }
    internal static PurchaseReceiptDecisionLine Create(Guid decisionId, Guid lineId, decimal quantity, PurchaseReceiptLineDecisionKind decision, string? reason)
    {
        if (lineId == Guid.Empty) throw new ArgumentException("Receipt line identity is required.", nameof(lineId)); if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision)); if (decision == PurchaseReceiptLineDecisionKind.Reject && quantity != 0) throw new ArgumentException("Rejected excess quantity must be zero.", nameof(quantity));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { PurchaseReceiptDecisionId = decisionId, PurchaseReceiptLineId = lineId, ApprovedExcessQuantity = quantity, Decision = decision, Reason = reason };
    }
}

/// <summary>
/// جذر قرار مراجعة استلام مركزي يحتفظ بتاريخ القرارات وبنودها.
/// </summary>
public sealed class PurchaseReceiptReview : AggregateRoot
{
    private readonly List<PurchaseReceiptDecision> _decisions = [];
    private PurchaseReceiptReview() { }
    public Guid SourcePurchaseReceiptId { get; private set; }
    public IReadOnlyCollection<PurchaseReceiptDecision> Decisions => _decisions.AsReadOnly();
    public static PurchaseReceiptReview Create(Guid receiptId) { if (receiptId == Guid.Empty) throw new ArgumentException("Receipt identity is required.", nameof(receiptId)); return new() { SourcePurchaseReceiptId = receiptId }; }
    public PurchaseReceiptDecision RecordDecision(PurchaseReceiptDecisionType type, string reason, Guid actor, DateTime atUtc,
        IEnumerable<(Guid LineId, decimal ApprovedExcess, PurchaseReceiptLineDecisionKind Decision, string? Reason)> lines)
    { if (_decisions.Count > 0 && atUtc < _decisions[^1].DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = PurchaseReceiptDecision.Create(Id, type, reason, actor, atUtc, lines); _decisions.Add(item); return item; }
}
