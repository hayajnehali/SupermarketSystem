using Branch.Domain.Pos.Shifts;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Shifts;

/// <summary>
/// يختبر فتح وردية الكاشير وانتقالاتها وتسوية درج النقد والتحقق من حفظ فرق النقد بصورة صحيحة.
/// </summary>
public sealed class CashierShiftTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static CashierShift CreateOpenShift()
        => CashierShift.Open(Guid.NewGuid(), Guid.NewGuid(), Now, 50m, Guid.NewGuid());

    [Fact]
    public void Open_ShouldCreateShiftWithOpeningFloatAndOpenStatus()
    {
        var shift = CreateOpenShift();

        Assert.NotEqual(Guid.Empty, shift.Id);
        Assert.Equal(CashierShiftStatus.Open, shift.Status);
        Assert.Equal(50m, shift.OpeningCashAmount);
        Assert.Equal(Now, shift.OpenedAtUtc);
        Assert.Null(shift.Reconciliation);
        Assert.Null(shift.ClosedAtUtc);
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
    public void CompleteClosing_ShouldAllowExactReconciliationWithoutDifferenceReason()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 100m, 100m);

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
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 100m, 99m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectInvalidCloseDetailsWithoutMutatingShift()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();

        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.Empty, Now.AddHours(8), 100m, 100m));
        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), DateTime.SpecifyKind(Now.AddHours(8), DateTimeKind.Local), 100m, 100m));
        Assert.Throws<ArgumentException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(-1), 100m, 100m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), -1m, 100m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 100m, -1m));

        Assert.Equal(CashierShiftStatus.Closing, shift.Status);
        Assert.Null(shift.Reconciliation);
        Assert.Null(shift.ClosedAtUtc);
    }

    [Fact]
    public void CompleteClosing_ShouldRejectSecondClose()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();
        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 100m, 100m);

        Assert.Throws<InvalidOperationException>(() =>
            shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(9), 100m, 100m));
    }

    [Fact]
    public void BeginClosing_ShouldRejectShiftThatIsNotOpen()
    {
        var shift = CreateOpenShift();
        shift.BeginClosing();
        shift.CompleteClosing(Guid.NewGuid(), Now.AddHours(8), 100m, 100m);

        Assert.Throws<InvalidOperationException>(() => shift.BeginClosing());
    }
}
