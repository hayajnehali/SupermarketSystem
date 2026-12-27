using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Procurement.PurchaseRequestReviews;

/// <summary>
/// حالات قرار المراجعة المركزية لطلب الشراء.
/// </summary>
public enum PurchaseRequestDecisionKind : byte { Approve = 1, Reject = 2, ReturnForCorrection = 3 }
/// <summary>
/// نتائج قرار سطر طلب الشراء.
/// </summary>
public enum PurchaseRequestLineDecisionKind : byte { Approve = 1, Reject = 2, Adjust = 3 }

/// <summary>
/// سطر كمية موثق ضمن قرار مركزي لطلب شراء.
/// </summary>
public sealed class PurchaseRequestDecisionLine : EntityBase
{
    private PurchaseRequestDecisionLine() { }
    public Guid PurchaseRequestLineId { get; private set; }
    public decimal? ApprovedQuantity { get; private set; }
    public PurchaseRequestLineDecisionKind Decision { get; private set; }
    public string? Reason { get; private set; }
    internal static PurchaseRequestDecisionLine Create(Guid lineId, decimal? quantity, PurchaseRequestLineDecisionKind decision, string? reason)
    {
        if (lineId == Guid.Empty) throw new ArgumentException("Request line identity is required.", nameof(lineId));
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        if (decision is PurchaseRequestLineDecisionKind.Approve or PurchaseRequestLineDecisionKind.Adjust && (!quantity.HasValue || quantity <= 0)) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (decision == PurchaseRequestLineDecisionKind.Reject && quantity.HasValue) throw new ArgumentException("Rejected lines cannot carry an approved quantity.", nameof(quantity));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new PurchaseRequestDecisionLine { PurchaseRequestLineId = lineId, ApprovedQuantity = quantity, Decision = decision, Reason = reason };
    }
}

/// <summary>
/// قرار append-only يملك تاريخ قرارات طلب الشراء المركزي وبنوده.
/// </summary>
public sealed class PurchaseRequestDecision : EntityBase
{
    private readonly List<PurchaseRequestDecisionLine> _lines = [];
    private PurchaseRequestDecision() { }
    public PurchaseRequestDecisionKind Decision { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public IReadOnlyCollection<PurchaseRequestDecisionLine> Lines => _lines.AsReadOnly();
    internal static PurchaseRequestDecision Create(PurchaseRequestDecisionKind decision, string reason, Guid actor, DateTime atUtc,
        IEnumerable<(Guid LineId, decimal? Quantity, PurchaseRequestLineDecisionKind Decision, string? Reason)> lines)
    {
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); EnsureUtc(atUtc, nameof(atUtc));
        ArgumentNullException.ThrowIfNull(lines); var materialized = lines.ToArray(); if (materialized.Length == 0) throw new ArgumentException("A decision requires at least one line.", nameof(lines));
        if (materialized.Select(x => x.LineId).Distinct().Count() != materialized.Length) throw new ArgumentException("A request line can occur once per decision.", nameof(lines));
        var result = new PurchaseRequestDecision { Decision = decision, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc };
        foreach (var line in materialized) result._lines.Add(PurchaseRequestDecisionLine.Create(line.LineId, line.Quantity, line.Decision, line.Reason));
        if (decision == PurchaseRequestDecisionKind.Reject && result._lines.Any(x => x.Decision != PurchaseRequestLineDecisionKind.Reject)) throw new ArgumentException("A rejected request cannot contain approved decision lines.", nameof(lines));
        return result;
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// جذر سجل المراجعة المركزي لطلب شراء وارد من الفرع؛ يحتفظ بكل القرارات.
/// </summary>
public sealed class PurchaseRequestReview : AggregateRoot
{
    private readonly List<PurchaseRequestDecision> _decisions = [];
    private PurchaseRequestReview() { }
    public Guid SourcePurchaseRequestId { get; private set; }
    public IReadOnlyCollection<PurchaseRequestDecision> Decisions => _decisions.AsReadOnly();
    public static PurchaseRequestReview Create(Guid sourceRequestId)
    { if (sourceRequestId == Guid.Empty) throw new ArgumentException("Source request identity is required.", nameof(sourceRequestId)); return new() { SourcePurchaseRequestId = sourceRequestId }; }
    public PurchaseRequestDecision RecordDecision(PurchaseRequestDecisionKind decision, string reason, Guid actor, DateTime atUtc,
        IEnumerable<(Guid LineId, decimal? Quantity, PurchaseRequestLineDecisionKind Decision, string? Reason)> lines)
    { if (_decisions.Count > 0 && atUtc < _decisions[^1].DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = PurchaseRequestDecision.Create(decision, reason, actor, atUtc, lines); _decisions.Add(item); return item; }
}
