using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يمثل وردية كاشير واحدة على جهاز POS محدد؛ يدير دورة حياة الوردية وحركات درج النقد والتسوية النهائية.
/// منع فتح ورديتين نشطتين للكاشير نفسه يُفرض لاحقاً بفهرس SQL Server فريد مفلتر داخل قاعدة الفرع.
/// </summary>
public sealed class CashierShift : AggregateRoot
{
    private readonly List<CashDrawerTransaction> _cashDrawerTransactions = [];

    private CashierShift()
    {
    }

    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public CashierShiftStatus Status { get; private set; }
    public DateTime OpenedAtUtc { get; private set; }
    public decimal OpeningCashAmount { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public Guid? ClosedByEmployeeId { get; private set; }
    public Guid CreatedOperationId { get; private set; }
    public CashDrawerReconciliation? Reconciliation { get; private set; }
    public IReadOnlyCollection<CashDrawerTransaction> CashDrawerTransactions => _cashDrawerTransactions.AsReadOnly();

    /// <summary>
    /// يفتح وردية على جهاز POS محدد، ويسجل رصيد الافتتاح كحركة درج مستقلة عندما يكون أكبر من صفر.
    /// </summary>
    public static CashierShift Open(
        Guid cashierEmployeeId,
        Guid posDeviceId,
        DateTime openedAtUtc,
        decimal openingCashAmount,
        Guid createdOperationId)
    {
        EnsureIdentity(cashierEmployeeId, nameof(cashierEmployeeId));
        EnsureIdentity(posDeviceId, nameof(posDeviceId));
        EnsureIdentity(createdOperationId, nameof(createdOperationId));
        EnsureUtc(openedAtUtc, nameof(openedAtUtc));

        if (openingCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(openingCashAmount), "Opening cash amount cannot be negative.");

        var shift = new CashierShift
        {
            CashierEmployeeId = cashierEmployeeId,
            PosDeviceId = posDeviceId,
            OpenedAtUtc = openedAtUtc,
            OpeningCashAmount = openingCashAmount,
            CreatedOperationId = createdOperationId,
            Status = CashierShiftStatus.Open
        };

        if (openingCashAmount > 0)
        {
            shift._cashDrawerTransactions.Add(CashDrawerTransaction.CreateOpeningFloat(
                shift.Id, openingCashAmount, cashierEmployeeId, openedAtUtc, createdOperationId));
        }

        return shift;
    }

    /// <summary>
    /// يسجل حركة مالية غير قابلة للتعديل في درج الوردية المفتوحة، مع منع إعادة استخدام مفتاح العملية داخل الوردية.
    /// المبالغ موجبة؛ ApprovedAdjustment زيادة فقط، أما النقص فيسجل CashOut بسبب واضح.
    /// </summary>
    public CashDrawerTransaction RecordCashDrawerTransaction(
        CashDrawerTransactionType transactionType,
        decimal amount,
        Guid recordedByEmployeeId,
        DateTime recordedAtUtc,
        Guid operationId,
        string? sourceTransactionType = null,
        Guid? sourceTransactionId = null,
        string? reason = null)
    {
        EnsureStatus(CashierShiftStatus.Open);
        EnsureIdentity(operationId, nameof(operationId));
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));
        if (recordedAtUtc < OpenedAtUtc)
            throw new ArgumentException("Drawer transaction time cannot be earlier than shift opening.", nameof(recordedAtUtc));

        if (_cashDrawerTransactions.Any(x => x.OperationId == operationId))
            throw new InvalidOperationException("A drawer transaction with this operation ID already exists in the shift.");

        var transaction = CashDrawerTransaction.Create(
            Id,
            transactionType,
            amount,
            sourceTransactionType,
            sourceTransactionId,
            recordedByEmployeeId,
            recordedAtUtc,
            reason,
            operationId);

        _cashDrawerTransactions.Add(transaction);
        return transaction;
    }

    /// <summary>
    /// يحسب النقد المتوقع من رصيد الافتتاح وجميع الحركات المسجلة؛ لا يعتمد على الرصيد المعدود يدوياً.
    /// </summary>
    public decimal CalculateExpectedCashAmount()
        => _cashDrawerTransactions.Sum(x => x.GetCashImpact());

    /// <summary>
    /// ينقل الوردية المفتوحة إلى حالة Closing لإيقاف عمليات البيع وحركات الدرج قبل عدّ النقد وإتمام التسوية.
    /// </summary>
    public void BeginClosing()
    {
        EnsureStatus(CashierShiftStatus.Open);
        Status = CashierShiftStatus.Closing;
    }

    /// <summary>
    /// يغلق الوردية بعد تمرير الرصيد المتوقع المحسوب من سجل حركات الدرج والرصيد المعدود فعلياً؛
    /// ينشئ تسوية غير قابلة للتعديل ويحفظ سبب أي فرق.
    /// </summary>
    public void CompleteClosing(
        Guid closedByEmployeeId,
        DateTime closedAtUtc,
        decimal expectedCashAmount,
        decimal countedCashAmount,
        string? differenceReason = null)
    {
        EnsureStatus(CashierShiftStatus.Closing);
        EnsureIdentity(closedByEmployeeId, nameof(closedByEmployeeId));
        EnsureUtc(closedAtUtc, nameof(closedAtUtc));

        if (closedAtUtc < OpenedAtUtc)
            throw new ArgumentException("Shift close time cannot be earlier than its opening time.", nameof(closedAtUtc));

        if (_cashDrawerTransactions.Count > 0
            && closedAtUtc < _cashDrawerTransactions.Max(x => x.RecordedAtUtc))
        {
            throw new ArgumentException(
                "Shift close time cannot be earlier than the latest cash drawer transaction.",
                nameof(closedAtUtc));
        }

        if (expectedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedCashAmount));
        if (countedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(countedCashAmount));

        var calculatedExpectedCashAmount = CalculateExpectedCashAmount();
        if (expectedCashAmount != calculatedExpectedCashAmount)
            throw new ArgumentException("Expected cash must match the opening float and posted drawer transactions.", nameof(expectedCashAmount));

        var difference = countedCashAmount - expectedCashAmount;
        if (difference != 0 && string.IsNullOrWhiteSpace(differenceReason))
            throw new ArgumentException("A reason is required when the counted cash differs from expected cash.", nameof(differenceReason));
        if (differenceReason is { Length: > 1000 })
            throw new ArgumentOutOfRangeException(nameof(differenceReason));

        Reconciliation = CashDrawerReconciliation.Create(
            Id,
            expectedCashAmount,
            countedCashAmount,
            closedByEmployeeId,
            closedAtUtc,
            differenceReason);

        ClosedByEmployeeId = closedByEmployeeId;
        ClosedAtUtc = closedAtUtc;
        Status = CashierShiftStatus.Closed;
    }

    private void EnsureStatus(CashierShiftStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Cashier shift must be in {expected} status to perform this operation.");
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}
