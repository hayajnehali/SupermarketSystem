using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يمثل وردية كاشير واحدة على جهاز POS محدد؛ يدير دورة حياة الوردية وحركات درج النقد والتسوية النهائية.
/// للكاشير وردية واحدة غير مغلقة، وكذلك للجهاز؛ يفرض ذلك فهرسان فريدان في قاعدة الفرع.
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
    /// <summary>
    /// The cash that the drawer should hold now. Every transaction changes it, so a sale and a cash count that run at
    /// the same time cannot both be saved without knowing of each other.
    /// </summary>
    public decimal ExpectedCashAmount { get; private set; }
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
            ExpectedCashAmount = openingCashAmount,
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
        CashDrawerSourceType? sourceTransactionType = null,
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
        var expected = ExpectedCashAmount + transaction.GetCashImpact();
        if (expected < 0)
            throw new RuleViolationException("CashierShift.NotEnoughCash", "The drawer does not hold this much cash.");

        _cashDrawerTransactions.Add(transaction);
        ExpectedCashAmount = expected;
        return transaction;
    }

    /// <summary>
    /// يحسب النقد المتوقع من رصيد الافتتاح وجميع الحركات المسجلة؛ لا يعتمد على الرصيد المعدود يدوياً.
    /// </summary>
    public decimal CalculateExpectedCashAmount()
        => _cashDrawerTransactions.Sum(x => x.GetCashImpact());

    /// <summary>
    /// يثبّت النقد الذي عدّه الموظف قبل أن يرى المتوقع، ويوقف البيع. يغلق الوردية فوراً إذا لم يوجد فرق، وإلا ينتظر السبب.
    /// </summary>
    /// <remarks>Needs all drawer transactions, because the expected amount is proven against them.</remarks>
    public void CountCash(Guid countedByEmployeeId, decimal countedCashAmount, DateTime countedAtUtc)
    {
        EnsureStatus(CashierShiftStatus.Open);
        EnsureIdentity(countedByEmployeeId, nameof(countedByEmployeeId));
        EnsureUtc(countedAtUtc, nameof(countedAtUtc));
        if (countedAtUtc < OpenedAtUtc)
            throw new ArgumentException("The count cannot be earlier than the shift opening.", nameof(countedAtUtc));
        if (ExpectedCashAmount != CalculateExpectedCashAmount())
            throw new InvalidOperationException("The expected cash does not match the drawer transactions.");

        Reconciliation = CashDrawerReconciliation.Create(Id, ExpectedCashAmount, countedCashAmount, countedByEmployeeId, countedAtUtc);
        Status = CashierShiftStatus.Closing;
        if (Reconciliation.DifferenceAmount == 0)
            Close(countedByEmployeeId, countedAtUtc);
    }

    /// <summary>
    /// يسجل سبب الفرق مرة واحدة ويغلق الوردية؛ المبلغ المعدود لا يتغير بعد ظهور الفرق.
    /// </summary>
    public void ExplainCashDifference(Guid explainedByEmployeeId, string reason, DateTime explainedAtUtc)
    {
        EnsureStatus(CashierShiftStatus.Closing);
        EnsureIdentity(explainedByEmployeeId, nameof(explainedByEmployeeId));
        EnsureUtc(explainedAtUtc, nameof(explainedAtUtc));
        (Reconciliation ?? throw new InvalidOperationException("The cash count of the shift is not loaded.")).ExplainDifference(reason);
        Close(explainedByEmployeeId, explainedAtUtc);
    }

    private void Close(Guid employeeId, DateTime atUtc)
    {
        ClosedByEmployeeId = employeeId;
        ClosedAtUtc = atUtc;
        Status = CashierShiftStatus.Closed;
    }

    private void EnsureStatus(CashierShiftStatus expected)
    {
        if (Status != expected)
            throw new RuleViolationException("CashierShift.WrongStatus", $"The shift is {Status}, not {expected}.");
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
