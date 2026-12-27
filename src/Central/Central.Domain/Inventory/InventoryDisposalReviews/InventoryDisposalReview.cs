using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Inventory.InventoryDisposalReviews;

/// <summary>
/// نتيجة المراجعة المركزية لطلب إتلاف مخزون.
/// </summary>
public enum InventoryDisposalDecisionKind : byte { Approve = 1, Reject = 2, ReturnForCorrection = 3 }

/// <summary>
/// قرار كمية موثق لسطر طلب الإتلاف.
/// </summary>
public sealed class InventoryDisposalDecisionLine : EntityBase
{
    private InventoryDisposalDecisionLine() { }
    public Guid RequestLineId { get; private set; }
    public decimal ApprovedQuantity { get; private set; }
    public bool IsApproved { get; private set; }
    public string? Reason { get; private set; }
    internal static InventoryDisposalDecisionLine Create(Guid lineId, decimal quantity, bool approved, string? reason)
    { if (lineId == Guid.Empty) throw new ArgumentException("Request line identity is required.", nameof(lineId)); if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (!approved && quantity != 0) throw new ArgumentException("Rejected line quantity must be zero.", nameof(quantity)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { RequestLineId = lineId, ApprovedQuantity = quantity, IsApproved = approved, Reason = reason }; }
}

/// <summary>
/// قرار مركزي غير قابل للاستبدال لطلب إتلاف مع كميات كل سطر.
/// </summary>
public sealed class InventoryDisposalDecision : EntityBase
{
    private readonly List<InventoryDisposalDecisionLine> _lines = [];
    private InventoryDisposalDecision() { }
    public InventoryDisposalDecisionKind Decision { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public IReadOnlyCollection<InventoryDisposalDecisionLine> Lines => _lines.AsReadOnly();
    internal static InventoryDisposalDecision Create(InventoryDisposalDecisionKind decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, decimal Quantity, bool Approved, string? Reason)> lines)
    { if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); ArgumentNullException.ThrowIfNull(lines); var items = lines.ToArray(); if (items.Length == 0 || items.Select(x => x.LineId).Distinct().Count() != items.Length) throw new ArgumentException("Decision requires unique lines.", nameof(lines)); var result = new InventoryDisposalDecision { Decision = decision, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; foreach (var item in items) result._lines.Add(InventoryDisposalDecisionLine.Create(item.LineId, item.Quantity, item.Approved, item.Reason)); if (decision == InventoryDisposalDecisionKind.Reject && result._lines.Any(x => x.IsApproved)) throw new ArgumentException("Rejected request cannot contain approved lines.", nameof(lines)); return result; }
}

/// <summary>
/// جذر المراجعة المركزية لطلب إتلاف؛ يرسل القرار الموثق للفرع ولا يغيّر مخزونه مباشرة.
/// </summary>
public sealed class InventoryDisposalReview : AggregateRoot
{
    private readonly List<InventoryDisposalDecision> _decisions = [];
    private InventoryDisposalReview() { }
    public Guid SourceRequestId { get; private set; }
    public IReadOnlyCollection<InventoryDisposalDecision> Decisions => _decisions.AsReadOnly();
    public static InventoryDisposalReview Create(Guid sourceRequestId) { if (sourceRequestId == Guid.Empty) throw new ArgumentException("Request identity is required.", nameof(sourceRequestId)); return new() { SourceRequestId = sourceRequestId }; }
    public InventoryDisposalDecision RecordDecision(InventoryDisposalDecisionKind decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, decimal Quantity, bool Approved, string? Reason)> lines)
    { if (_decisions.Count > 0 && atUtc < _decisions[^1].DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var result = InventoryDisposalDecision.Create(decision, reason, actor, atUtc, lines); _decisions.Add(result); return result; }
}
