using Branch.Domain.Pos.Shifts;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Shifts;

/// <summary>
/// يختبر فتح وردية الكاشير وحركات درج النقد غير القابلة للتعديل ومنع التكرار وأثر كل حركة على الرصيد المتوقع والتسوية.
/// </summary>
public sealed class CashierShiftTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static CashierShift CreateOpenShift()
        => CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), Now, 50m, Guid.NewGuid());

    [Fact]
    public void Open_ShouldCreateShiftAndOpeningFloatTransaction()
    {
        var shift = CreateOpenShift();

        Assert.NotEqual(Guid.Empty, shift.Id);
        Assert.Equal(CashierShiftStatus.Open, shift.Status);
        Assert.Equal(50m, shift.OpeningCashAmount);
        Assert.Equal(Now, shift.OpenedAtUtc);
        Assert.Null(shift.Reconciliation);
        Assert.Null(shift.ClosedAtUtc);
        var opening = Assert.Single(shift.CashDrawerTransactions);
        Assert.Equal(CashDrawerTransactionType.OpeningFloat, opening.TransactionType);
        Assert.Equal(50m, opening.Amount);
        Assert.Equal(shift.CreatedOperationId, opening.OperationId);
        Assert.Equal(50m, shift.CalculateExpectedCashAmount());
    }

    [Fact]
    public void Open_ShouldNotCreateZeroValueOpeningTransaction()
    {
        var shift = CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), Now, 0m, Guid.NewGuid());

        Assert.Empty(shift.CashDrawerTransactions);
        Assert.Equal(0m, shift.CalculateExpectedCashAmount());
    }

    [Fact]
    public void Open_ShouldRejectEmptyRequiredIdentities()
    {
        Assert.Throws<ArgumentException>(() =>
            CashierShift.Open(Guid.Empty, Guid.NewGuid(), Now, 0m, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            CashierShift.Open(Guid.NewGuid(), Guid.Empty, Now, 0m, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), Now, 0m, Guid.Empty));
    }

    [Fact]
    public void Open_ShouldRejectNegativeOpeningCashAndNonUtcTimestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), Now, -0.01m, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), DateTime.SpecifyKind(Now, DateTimeKind.Local), 0m, Guid.NewGuid()));
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldApplyCorrectCashDirections()
    {
        var shift = CreateOpenShift();
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashSale, 30m, Guid.NewGuid(), Now.AddMinutes(1),
            Guid.NewGuid(), "Invoice", Guid.NewGuid());
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashRefund, 5m, Guid.NewGuid(), Now.AddMinutes(2),
            Guid.NewGuid(), "Refund", Guid.NewGuid());
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 10m, Guid.NewGuid(), Now.AddMinutes(3),
            Guid.NewGuid(), reason: "Petty cash returned");
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashOut, 8m, Guid.NewGuid(), Now.AddMinutes(4),
            Guid.NewGuid(), reason: "Cash collection");
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.ApprovedAdjustment, 2m, Guid.NewGuid(), Now.AddMinutes(5),
            Guid.NewGuid(), reason: "Approved positive correction");

        Assert.Equal(79m, shift.CalculateExpectedCashAmount());
        Assert.Equal(6, shift.CashDrawerTransactions.Count);
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldRequireInvoiceAndRefundSources()
    {
        var shift = CreateOpenShift();

        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashSale, 10m, Guid.NewGuid(), Now,
                Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashRefund, 10m, Guid.NewGuid(), Now,
                Guid.NewGuid(), "Invoice", Guid.NewGuid()));
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldRequireReasonsForManualMovements()
    {
        var shift = CreateOpenShift();

        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.NewGuid(), Now, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashOut, 1m, Guid.NewGuid(), Now, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.ApprovedAdjustment, 1m, Guid.NewGuid(), Now, Guid.NewGuid()));
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldRejectNonPositiveAmountsAndInvalidActors()
    {
        var shift = CreateOpenShift();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 0m, Guid.NewGuid(), Now, Guid.NewGuid(), reason: "Deposit"));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.Empty, Now, Guid.NewGuid(), reason: "Deposit"));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.NewGuid(),
                DateTime.SpecifyKind(Now, DateTimeKind.Local), Guid.NewGuid(), reason: "Deposit"));
        Assert.Throws<ArgumentException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.NewGuid(),
                Now.AddMinutes(-1), Guid.NewGuid(), reason: "Backdated deposit"));
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldRejectDuplicateOperationId()
    {
        var shift = CreateOpenShift();
        var operationId = Guid.NewGuid();
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.NewGuid(), Now, operationId, reason: "Deposit");

        Assert.Throws<InvalidOperationException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashOut, 1m, Guid.NewGuid(), Now, operationId, reason: "Withdrawal"));
        Assert.Equal(2, shift.CashDrawerTransactions.Count);
        Assert.Contains(shift.CashDrawerTransactions, x => x.OperationId == operationId);
    }

    [Fact]
    public void RecordCashDrawerTransaction_ShouldRejectOpeningFloatFromPublicWorkflow()
    {
        var shift = CreateOpenShift();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.OpeningFloat, 1m, Guid.NewGuid(), Now, Guid.NewGuid()));
    }

    [Fact]
    public void BeginClosing_ShouldPreventFurtherDrawerTransactions()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        Assert.Throws<InvalidOperationException>(() =>
            shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 1m, Guid.NewGuid(), Now, Guid.NewGuid(), reason: "Late deposit"));
    }

    [Fact]
    public void BeginClosing_ShouldMoveOnlyOpenShiftToClosing()
    {
        var shift = CreateOpenShift();

        shift.BeginClosing();

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Throws<InvalidOperationException>(() => shift.BeginClosing());
    }

    [Fact]
    public void CompleteClosing_ShouldCreateReconciliationAndCloseShift()
    {
        var shift = CreateOpenShift();
        shift.RecordCashDrawerTransaction(CashDrawerTransactionType.CashIn, 75.5m, Guid.NewGuid(), Now.AddHours(1),
            Guid.NewGuid(), reason: "Cash replenishment");
        shift.BeginClosing();

        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 125.500m, 120.000m, "Short cash");

        Assert.Equal(CashierShiftStatus.Closed, shift.Status);
        Assert.Equal(Now.AddHours(8), shift.ClosedAtUtc);
        Assert.NotNull(shift.ClosedByEmployeeId);
        Assert.NotNull(shift.Reconciliation);
        Assert.Equal(125.500m, shift.Reconciliation!.ExpectedCashAmount);
        Assert.Equal(120.000m, shift.Reconciliation.CountedCashAmount);
        Assert.Equal(-5.500m, shift.Reconciliation.DifferenceAmount);
        Assert.Equal("Short cash", shift.Reconciliation.DifferenceReason);
        Assert.Equal(shift.Id, shift.Reconciliation.CashierShiftId);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectCloseBeforeLatestDrawerTransactionWithoutMutatingShift()
    {
        var shift = CreateOpenShift();
        shift.RecordCashDrawerTransaction(
            CashDrawerTransactionType.CashIn,
            25m,
            Guid.NewGuid(),
            Now.AddHours(2),
            Guid.NewGuid(),
            reason: "Cash replenishment");
        shift.BeginClosing();

        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(1), 75m, 75m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
        Assert.Null(shift.ClosedAtUtc);
        Assert.Null(shift.ClosedByEmployeeId);
    }

    [Fact]
    public void CompleteClosing_ShouldAllowExactReconciliationWithoutDifferenceReason()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 50m, 50m);

        Assert.Equal(0m, shift.Reconciliation!.DifferenceAmount);
        Assert.Null(shift.Reconciliation.DifferenceReason);
        Assert.Equal(CashierShiftStatus.Closed, shift.Status);
    }

    [Fact]
    public void CompleteClosing_ShouldRequireReasonWhenCashDiffers()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 50m, 49m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectExpectedCashThatDoesNotMatchDrawerLedger()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 51m, 51m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectInvalidCloseDetailsWithoutMutatingShift()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.Empty, Now.AddHours(8), 50m, 50m));
        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), DateTime.SpecifyKind(Now.AddHours(8), DateTimeKind.Local), 50m, 50m));
        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(-1), 50m, 50m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), -1m, 50m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 50m, -1m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
        Assert.Null(shift.ClosedAtUtc);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectSecondClose()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();
        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 50m, 50m);

        Assert.Throws<InvalidOperationException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(9), 50m, 50m));
    }

    [Fact]
    public void BeginClosing_ShouldRejectShiftThatIsNotOpen()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();
        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 50m, 50m);

        Assert.Throws<InvalidOperationException>(() => shift.BeginClosing());
    }
}
