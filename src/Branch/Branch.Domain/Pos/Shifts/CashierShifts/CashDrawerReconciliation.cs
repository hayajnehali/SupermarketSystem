using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// تسوية درج الوردية: المتوقع والمعدود والفرق ومن عدّ. تُنشأ من CashierShift فقط، ولا يتغير فيها بعد ذلك إلا سبب الفرق مرة واحدة.
/// </summary>
public sealed class CashDrawerReconciliation : EntityBase
{
    private CashDrawerReconciliation()
    {
    }

    public Guid CashierShiftId { get; private set; }
    public decimal ExpectedCashAmount { get; private set; }
    public decimal CountedCashAmount { get; private set; }
    /// <summary>Counted minus expected: negative when cash is missing.</summary>
    public decimal DifferenceAmount { get; private set; }
    public string? DifferenceReason { get; private set; }
    public Guid ReconciledByEmployeeId { get; private set; }
    public DateTime ReconciledAtUtc { get; private set; }

    internal static CashDrawerReconciliation Create(
        Guid cashierShiftId, decimal expectedCashAmount, decimal countedCashAmount, Guid reconciledByEmployeeId, DateTime reconciledAtUtc)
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

        return new CashDrawerReconciliation
        {
            CashierShiftId = cashierShiftId,
            ExpectedCashAmount = expectedCashAmount,
            CountedCashAmount = countedCashAmount,
            DifferenceAmount = countedCashAmount - expectedCashAmount,
            ReconciledByEmployeeId = reconciledByEmployeeId,
            ReconciledAtUtc = reconciledAtUtc
        };
    }

    internal void ExplainDifference(string reason)
    {
        if (DifferenceAmount == 0 || DifferenceReason is not null)
            throw new RuleViolationException("CashierShift.NothingToExplain", "There is no open cash difference.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000)
            throw new ArgumentOutOfRangeException(nameof(reason));
        DifferenceReason = reason.Trim();
    }
}
