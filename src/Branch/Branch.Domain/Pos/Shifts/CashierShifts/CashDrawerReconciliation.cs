using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يمثل التسوية النهائية لدرج النقد عند إغلاق وردية؛ يحتفظ بالرصيد المتوقع والمعدود والفرق وسببه وموظف التسوية.
/// يُنشأ حصراً من CashierShift ولا يوفر عمليات تعديل بعد الإنشاء.
/// </summary>
public sealed class CashDrawerReconciliation : EntityBase
{
    private CashDrawerReconciliation()
    {
    }

    public Guid CashierShiftId { get; private set; }
    public decimal ExpectedCashAmount { get; private set; }
    public decimal CountedCashAmount { get; private set; }
    public decimal DifferenceAmount { get; private set; }
    public string? DifferenceReason { get; private set; }
    public Guid ReconciledByEmployeeId { get; private set; }
    public DateTime ReconciledAtUtc { get; private set; }

    /// <summary>
    /// ينشئ تسوية مرتبطة بالوردية، ويحسب الفرق داخلياً حتى لا يستطيع المستدعي تمرير قيمة فرق غير متوافقة.
    /// </summary>
    internal static CashDrawerReconciliation Create(
        Guid cashierShiftId,
        decimal expectedCashAmount,
        decimal countedCashAmount,
        Guid reconciledByEmployeeId,
        DateTime reconciledAtUtc,
        string? differenceReason)
    {
        if (cashierShiftId == Guid.Empty)
            throw new ArgumentException("Cashier shift ID cannot be empty.", nameof(cashierShiftId));
        if (reconciledByEmployeeId == Guid.Empty)
            throw new ArgumentException("Reconciliation actor ID cannot be empty.", nameof(reconciledByEmployeeId));
        if (expectedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedCashAmount));
        if (countedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(countedCashAmount));
        if (reconciledAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(reconciledAtUtc));

        var difference = countedCashAmount - expectedCashAmount;
        if (difference != 0 && string.IsNullOrWhiteSpace(differenceReason))
            throw new ArgumentException("A reason is required for a cash discrepancy.", nameof(differenceReason));
        if (differenceReason is { Length: > 1000 })
            throw new ArgumentOutOfRangeException(nameof(differenceReason));

        return new CashDrawerReconciliation
        {
            CashierShiftId = cashierShiftId,
            ExpectedCashAmount = expectedCashAmount,
            CountedCashAmount = countedCashAmount,
            DifferenceAmount = difference,
            DifferenceReason = differenceReason,
            ReconciledByEmployeeId = reconciledByEmployeeId,
            ReconciledAtUtc = reconciledAtUtc
        };
    }
}
