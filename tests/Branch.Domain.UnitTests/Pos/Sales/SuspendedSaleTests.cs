using Branch.Domain.Pos.Sales;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Sales;

/// <summary>
/// يختبر إنشاء سلال POS المعلّقة وبنودها وانتقالات الاستئناف والإلغاء وحماية السعر المعروض من اعتباره سعراً معتمداً.
/// </summary>
public sealed class SuspendedSaleTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static SuspendedSale CreateSuspendedSale()
        => SuspendedSale.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, Now.AddMinutes(1));

    [Fact]
    public void Create_ShouldInitializeSuspendedSaleWithContext()
    {
        var shiftId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();

        var sale = SuspendedSale.Create(shiftId, employeeId, deviceId, Now, Now.AddMinutes(1));

        Assert.NotEqual(Guid.Empty, sale.Id);
        Assert.Equal(shiftId, sale.CashierShiftId);
        Assert.Equal(employeeId, sale.CashierEmployeeId);
        Assert.Equal(deviceId, sale.PosDeviceId);
        Assert.Equal(SuspendedSaleStatus.Suspended, sale.Status);
        Assert.Empty(sale.Lines);
        Assert.Null(sale.ResumedAtUtc);
    }

    [Fact]
    public void Create_ShouldRejectInvalidIdentityAndTime()
    {
        Assert.Throws<ArgumentException>(() =>
            SuspendedSale.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Now, Now));
        Assert.Throws<ArgumentException>(() =>
            SuspendedSale.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Now, Now));
        Assert.Throws<ArgumentException>(() =>
            SuspendedSale.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Now, Now));
        Assert.Throws<ArgumentException>(() =>
            SuspendedSale.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(1), Now));
        Assert.Throws<ArgumentException>(() =>
            SuspendedSale.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                DateTime.SpecifyKind(Now, DateTimeKind.Local), Now));
    }

    [Fact]
    public void AddLine_ShouldRetainProductUnitQuantityAndInformationalPrice()
    {
        var sale = CreateSuspendedSale();

        var line = sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2.5m, Now.AddMinutes(2), 1.275m);

        Assert.Equal(1, sale.Lines.Count);
        Assert.Same(line, Assert.Single(sale.Lines));
        Assert.Equal(2.5m, line.Quantity);
        Assert.Equal(1.275m, line.LastDisplayedUnitPrice);
        Assert.Equal(Now.AddMinutes(2), line.AddedAtUtc);
    }

    [Fact]
    public void AddLine_ShouldAllowMissingDisplayedPrice()
    {
        var sale = CreateSuspendedSale();

        var line = sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, Now.AddMinutes(2));

        Assert.Null(line.LastDisplayedUnitPrice);
    }

    [Fact]
    public void AddLine_ShouldRejectInvalidProductUnitQuantityPriceAndTime()
    {
        var sale = CreateSuspendedSale();

        Assert.Throws<ArgumentException>(() =>
            sale.AddLine(Guid.Empty, Guid.NewGuid(), 1m, Now.AddMinutes(2)));
        Assert.Throws<ArgumentException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.Empty, 1m, Now.AddMinutes(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 0m, Now.AddMinutes(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, Now.AddMinutes(2), -0.01m));
        Assert.Throws<ArgumentException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, DateTime.SpecifyKind(Now, DateTimeKind.Local)));
        Assert.Throws<ArgumentException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, Now));
        Assert.Empty(sale.Lines);
    }

    [Fact]
    public void Resume_ShouldTransitionAndRecordUtcTime()
    {
        var sale = CreateSuspendedSale();
        var resumedAt = Now.AddMinutes(5);

        sale.Resume(resumedAt);

        Assert.Equal(SuspendedSaleStatus.Resumed, sale.Status);
        Assert.Equal(resumedAt, sale.ResumedAtUtc);
    }

    [Fact]
    public void Resume_ShouldRejectInvalidOrRepeatedTransition()
    {
        var sale = CreateSuspendedSale();

        Assert.Throws<ArgumentException>(() => sale.Resume(Now));
        Assert.Throws<ArgumentException>(() =>
            sale.Resume(DateTime.SpecifyKind(Now.AddMinutes(2), DateTimeKind.Local)));

        sale.Resume(Now.AddMinutes(3));

        Assert.Throws<InvalidOperationException>(() => sale.Resume(Now.AddMinutes(4)));
        Assert.Throws<InvalidOperationException>(() => sale.AddLine(
            Guid.NewGuid(), Guid.NewGuid(), 1m, Now.AddMinutes(5)));
    }

    [Fact]
    public void Cancel_ShouldOnlyTransitionSuspendedSale()
    {
        var sale = CreateSuspendedSale();

        sale.Cancel();

        Assert.Equal(SuspendedSaleStatus.Cancelled, sale.Status);
        Assert.Throws<InvalidOperationException>(sale.Cancel);
        Assert.Throws<InvalidOperationException>(() => sale.Resume(Now.AddMinutes(3)));
        Assert.Throws<InvalidOperationException>(() =>
            sale.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, Now.AddMinutes(4)));
    }
}
