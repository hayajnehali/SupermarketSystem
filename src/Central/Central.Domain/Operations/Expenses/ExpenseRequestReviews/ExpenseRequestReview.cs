using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.Expenses.ExpenseRequestReviews;

/// <summary>
/// أنواع قرارات المراجعة المركزية لطلب المصروف.
/// </summary>
public enum ExpenseDecision : byte { Approve = 1, Reject = 2, ReturnForCorrection = 3 }

/// <summary>
/// قرار ثابت يذكر نسخة الطلب والمبلغ الذي جرى اعتماده.
/// </summary>
public sealed class ExpenseApproval : EntityBase
{
    private ExpenseApproval() { }
    public ExpenseDecision Decision { get; private set; }
    public int RequestRevisionNumber { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static ExpenseApproval Create(ExpenseDecision decision, int revision, decimal estimate, decimal? approved, string reason, Guid actor, DateTime atUtc)
    { if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision)); if (revision <= 0) throw new ArgumentOutOfRangeException(nameof(revision)); if (decision == ExpenseDecision.Approve ? !approved.HasValue || approved <= 0 || approved > estimate : approved.HasValue) throw new ArgumentOutOfRangeException(nameof(approved)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); EnsureUtc(atUtc); return new() { Decision = decision, RequestRevisionNumber = revision, ApprovedAmount = approved, Reason = reason.Trim(), DecidedByUserId = actor, DecidedAtUtc = atUtc }; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// جذر نسخة المراجعة المركزية لسجل طلب مصروف فرعي مع تاريخ القرارات.
/// </summary>
public sealed class ExpenseRequestReview : AggregateRoot
{
    private readonly List<ExpenseApproval> _approvals = [];
    private ExpenseRequestReview() { }
    public Guid SourceRequestId { get; private set; }
    public int CurrentRevisionNumber { get; private set; }
    public decimal EstimatedAmount { get; private set; }
    public IReadOnlyCollection<ExpenseApproval> Approvals => _approvals.AsReadOnly();
    public static ExpenseRequestReview Create(Guid requestId, int revision, decimal estimate)
    { if (requestId == Guid.Empty) throw new ArgumentException("Request identity is required.", nameof(requestId)); if (revision <= 0) throw new ArgumentOutOfRangeException(nameof(revision)); if (estimate <= 0) throw new ArgumentOutOfRangeException(nameof(estimate)); return new() { SourceRequestId = requestId, CurrentRevisionNumber = revision, EstimatedAmount = estimate }; }
    public void ReceiveRevision(int revision, decimal estimate) { if (revision != CurrentRevisionNumber + 1 || estimate <= 0) throw new ArgumentException("A new request revision must increment by one and carry a positive estimate."); CurrentRevisionNumber = revision; EstimatedAmount = estimate; }
    public ExpenseApproval Decide(ExpenseDecision decision, decimal? approved, string reason, Guid actor, DateTime atUtc)
    { if (_approvals.Any(x => x.RequestRevisionNumber == CurrentRevisionNumber)) throw new InvalidOperationException("Current revision already has an immutable decision."); if (_approvals.Count > 0 && atUtc < _approvals[^1].DecidedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = ExpenseApproval.Create(decision, CurrentRevisionNumber, EstimatedAmount, approved, reason, actor, atUtc); _approvals.Add(item); return item; }
}
