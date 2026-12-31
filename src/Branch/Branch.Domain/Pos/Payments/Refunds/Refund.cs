using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Pos.Payments.Refunds;

public enum PaymentRefundSourceType : byte { PosReturn = 1, OnlineOrderReturn = 2, PaidInvoiceCancellation = 3, OnlineOrderCancellation = 4 }
public enum PaymentRefundStatus : byte { Requested = 1, PendingApproval = 2, Processing = 3, PartiallyRefunded = 4, Completed = 5, Failed = 6, Cancelled = 7 }

/// <summary>
/// بند استرداد تابع للاسترداد؛ يحفظ مرجع سطر المصدر والكمية والمبلغ النقدي المخصص له.
/// </summary>
public sealed class RefundLine : EntityBase
{
    private RefundLine() { }
    public Guid? SourceLineId { get; private set; }
    public decimal? RefundedQuantity { get; private set; }
    public decimal LineRefundAmount { get; private set; }
    public string? AdjustmentReason { get; private set; }
    internal static RefundLine Create(Guid? sourceLineId, decimal? quantity, decimal amount, string? adjustmentReason)
    {
        if (sourceLineId == Guid.Empty) throw new ArgumentException("Optional source-line identity cannot be empty.", nameof(sourceLineId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (!sourceLineId.HasValue && string.IsNullOrWhiteSpace(adjustmentReason))
            throw new ArgumentException("A non-line refund requires an explicit adjustment reason.", nameof(adjustmentReason));
        if (adjustmentReason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(adjustmentReason));
        return new RefundLine { SourceLineId = sourceLineId, RefundedQuantity = quantity, LineRefundAmount = amount, AdjustmentReason = adjustmentReason };
    }
}

/// <summary>
/// تخصيص جزء من مبلغ الاسترداد إلى عملية دفع أصلية ناجحة؛ سقف الاسترداد التراكمي عبر عدة استردادات يُفرض بمعاملة Application.
/// </summary>
public sealed class RefundTenderAllocation : EntityBase
{
    private RefundTenderAllocation() { }
    public Guid OriginalPaymentTransactionId { get; private set; }
    public decimal AllocatedRefundAmount { get; private set; }
    internal static RefundTenderAllocation Create(Guid originalPaymentTransactionId, decimal amount)
    {
        if (originalPaymentTransactionId == Guid.Empty) throw new ArgumentException("Original tender identity cannot be empty.", nameof(originalPaymentTransactionId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        return new RefundTenderAllocation { OriginalPaymentTransactionId = originalPaymentTransactionId, AllocatedRefundAmount = amount };
    }
}

/// <summary>
/// جذر استرداد POS في Branch؛ يفرض الدفع النقدي ويطلب موافقة Central عند وجود وسيلة دفع إلكترونية أصلية.
/// </summary>
public sealed class Refund : AggregateRoot
{
    private readonly List<RefundLine> _lines = [];
    private readonly List<RefundTenderAllocation> _tenderAllocations = [];
    private Refund() { }
    public PaymentRefundSourceType SourceType { get; private set; }
    public Guid SourceTransactionId { get; private set; }
    public decimal RefundAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public Guid RefundPaymentMethodId { get; private set; }
    public PaymentRefundStatus Status { get; private set; } = PaymentRefundStatus.Requested;
    public Guid? ExceptionDecisionId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid IdempotencyKey { get; private set; }
    public bool RequiresCentralApproval { get; private set; }
    public IReadOnlyCollection<RefundLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<RefundTenderAllocation> TenderAllocations => _tenderAllocations.AsReadOnly();

    public static Refund CreatePosRefund(PaymentRefundSourceType sourceType, Guid sourceTransactionId, decimal refundAmount,
        string currencyCode, Guid cashRefundPaymentMethodId, bool refundMethodIsCash, bool hasElectronicOriginalTender,
        Guid requestedByEmployeeId, DateTime requestedAtUtc, string reason, Guid idempotencyKey)
    {
        if (sourceType is not (PaymentRefundSourceType.PosReturn or PaymentRefundSourceType.PaidInvoiceCancellation))
            throw new ArgumentOutOfRangeException(nameof(sourceType), "Branch POS refunds cannot originate from online-order return/cancellation sources.");
        EnsureIdentity(sourceTransactionId, nameof(sourceTransactionId)); EnsureIdentity(cashRefundPaymentMethodId, nameof(cashRefundPaymentMethodId));
        EnsureIdentity(requestedByEmployeeId, nameof(requestedByEmployeeId)); EnsureIdentity(idempotencyKey, nameof(idempotencyKey));
        if (!refundMethodIsCash) throw new InvalidOperationException("Customer refunds must be paid in cash.");
        if (refundAmount <= 0) throw new ArgumentOutOfRangeException(nameof(refundAmount));
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        if (currencyCode.Length != 3 || currencyCode.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency code must contain three ASCII letters.", nameof(currencyCode));
        EnsureRequiredText(reason, 1000, nameof(reason)); EnsureUtc(requestedAtUtc, nameof(requestedAtUtc));
        return new Refund { SourceType = sourceType, SourceTransactionId = sourceTransactionId, RefundAmount = refundAmount,
            CurrencyCode = currencyCode.ToUpperInvariant(), RefundPaymentMethodId = cashRefundPaymentMethodId,
            RequiresCentralApproval = hasElectronicOriginalTender, RequestedByEmployeeId = requestedByEmployeeId,
            RequestedAtUtc = requestedAtUtc, Reason = reason, IdempotencyKey = idempotencyKey };
    }
    public void AddLine(Guid? sourceLineId, decimal? refundedQuantity, decimal lineAmount, string? adjustmentReason = null)
    {
        EnsureRequested(); _lines.Add(RefundLine.Create(sourceLineId, refundedQuantity, lineAmount, adjustmentReason));
    }
    public void AllocateToOriginalTender(Guid originalPaymentTransactionId, decimal amount)
    {
        EnsureRequested();
        if (_tenderAllocations.Any(x => x.OriginalPaymentTransactionId == originalPaymentTransactionId))
            throw new InvalidOperationException("An original tender can be allocated only once per refund.");
        _tenderAllocations.Add(RefundTenderAllocation.Create(originalPaymentTransactionId, amount));
    }
    public void Submit()
    {
        EnsureRequested();
        if (_lines.Count == 0 || _lines.Sum(x => x.LineRefundAmount) != RefundAmount)
            throw new InvalidOperationException("Refund line amounts must total the refund amount exactly.");
        if (_tenderAllocations.Count == 0 || _tenderAllocations.Sum(x => x.AllocatedRefundAmount) != RefundAmount)
            throw new InvalidOperationException("Successful original-tender allocations must total the refund amount exactly.");
        Status = RequiresCentralApproval ? PaymentRefundStatus.PendingApproval : PaymentRefundStatus.Processing;
    }
    public void ApplyCentralDecision(bool approved, Guid decisionId)
    {
        if (Status != PaymentRefundStatus.PendingApproval) throw new InvalidOperationException("Refund is not awaiting Central approval.");
        if (decisionId == Guid.Empty) throw new ArgumentException("Central decision identity cannot be empty.", nameof(decisionId));
        ExceptionDecisionId = decisionId;
        Status = approved ? PaymentRefundStatus.Processing : PaymentRefundStatus.Cancelled;
    }
    public void CompleteCashPayout(DateTime completedAtUtc)
    {
        if (Status != PaymentRefundStatus.Processing) throw new InvalidOperationException("Refund is not approved and ready for cash payout.");
        EnsureUtc(completedAtUtc, nameof(completedAtUtc)); if (completedAtUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(completedAtUtc));
        CompletedAtUtc = completedAtUtc; Status = PaymentRefundStatus.Completed;
    }
    public void Fail()
    {
        if (Status != PaymentRefundStatus.Processing) throw new InvalidOperationException("Only a processing refund can fail.");
        Status = PaymentRefundStatus.Failed;
    }
    private void EnsureRequested() { if (Status != PaymentRefundStatus.Requested) throw new InvalidOperationException("Submitted refund contents are immutable."); }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
