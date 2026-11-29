using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stock;

/// <summary>
/// يختبر معادلة الرصيد المتاح وحدود الحجز والصرف والعزل والكميات غير المتاحة واستهلاك الحجز والإتلاف.
/// </summary>
public sealed class InventoryBalanceTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static InventoryBalance CreateBalance() =>
        InventoryBalance.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);

    [Fact]
    public void ReceiveAndReserve_ShouldKeepAvailableQuantityConsistent()
    {
        var balance = CreateBalance();
        balance.Receive(10m, Now.AddMinutes(1));
        balance.Reserve(3m, Now.AddMinutes(2));

        Assert.Equal(10m, balance.OnHandQuantity);
        Assert.Equal(3m, balance.ReservedQuantity);
        Assert.Equal(7m, balance.AvailableQuantity);
    }

    [Fact]
    public void Issue_ShouldNotConsumeReservedOrUnavailableQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(10m, Now.AddMinutes(1));
        balance.Reserve(4m, Now.AddMinutes(2));

        Assert.Throws<InvalidOperationException>(() => balance.Issue(7m, Now.AddMinutes(3)));
        balance.Issue(6m, Now.AddMinutes(3));

        Assert.Equal(4m, balance.OnHandQuantity);
        Assert.Equal(4m, balance.ReservedQuantity);
        Assert.Equal(0m, balance.AvailableQuantity);
    }

    [Fact]
    public void ConsumeReserved_ShouldDecreaseOnHandAndReservedTogether()
    {
        var balance = CreateBalance();
        balance.Receive(10m, Now.AddMinutes(1));
        balance.Reserve(4m, Now.AddMinutes(2));

        balance.ConsumeReserved(3m, Now.AddMinutes(3));

        Assert.Equal(7m, balance.OnHandQuantity);
        Assert.Equal(1m, balance.ReservedQuantity);
        Assert.Equal(6m, balance.AvailableQuantity);
    }

    [Fact]
    public void ConsumeReserved_ShouldNotExceedReservedQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(10m, Now.AddMinutes(1));
        balance.Reserve(2m, Now.AddMinutes(2));

        Assert.Throws<InvalidOperationException>(() => balance.ConsumeReserved(3m, Now.AddMinutes(3)));
        Assert.Equal(10m, balance.OnHandQuantity);
        Assert.Equal(2m, balance.ReservedQuantity);
    }

    [Fact]
    public void Quarantine_ShouldMoveAvailableToUnavailableWithoutChangingOnHand()
    {
        var balance = CreateBalance();
        balance.Receive(8m, Now.AddMinutes(1));
        balance.Quarantine(2m, Now.AddMinutes(2));

        Assert.Equal(8m, balance.OnHandQuantity);
        Assert.Equal(2m, balance.QuarantinedQuantity);
        Assert.Equal(6m, balance.AvailableQuantity);
    }

    [Fact]
    public void DisposeQuarantined_ShouldDecreaseOnHandAndQuarantinedTogether()
    {
        var balance = CreateBalance();
        balance.Receive(8m, Now.AddMinutes(1));
        balance.Quarantine(3m, Now.AddMinutes(2));

        balance.DisposeQuarantined(2m, Now.AddMinutes(3));

        Assert.Equal(6m, balance.OnHandQuantity);
        Assert.Equal(1m, balance.QuarantinedQuantity);
        Assert.Equal(5m, balance.AvailableQuantity);
    }

    [Fact]
    public void DisposeQuarantined_ShouldNotExceedQuarantinedQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(8m, Now.AddMinutes(1));
        balance.Quarantine(2m, Now.AddMinutes(2));

        Assert.Throws<InvalidOperationException>(() => balance.DisposeQuarantined(3m, Now.AddMinutes(3)));
        Assert.Equal(8m, balance.OnHandQuantity);
        Assert.Equal(2m, balance.QuarantinedQuantity);
    }

    [Fact]
    public void ReleaseReservation_ShouldNotExceedReservedQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(5m, Now.AddMinutes(1));
        balance.Reserve(2m, Now.AddMinutes(2));

        Assert.Throws<InvalidOperationException>(() => balance.ReleaseReservation(3m, Now.AddMinutes(3)));
        balance.ReleaseReservation(2m, Now.AddMinutes(3));

        Assert.Equal(0m, balance.ReservedQuantity);
        Assert.Equal(5m, balance.AvailableQuantity);
    }


    [Fact]
    public void ApplyStocktakeDecrease_ShouldNotConsumeReservedQuarantinedOrOtherUnavailableQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(10m, Now.AddMinutes(1));
        balance.Reserve(2m, Now.AddMinutes(2));
        balance.Quarantine(3m, Now.AddMinutes(3));
        balance.MarkOtherUnavailable(1m, Now.AddMinutes(4));

        Assert.Throws<InvalidOperationException>(() =>
            balance.ApplyStocktakeDecrease(5m, Now.AddMinutes(5)));

        balance.ApplyStocktakeDecrease(4m, Now.AddMinutes(5));

        Assert.Equal(6m, balance.OnHandQuantity);
        Assert.Equal(2m, balance.ReservedQuantity);
        Assert.Equal(3m, balance.QuarantinedQuantity);
        Assert.Equal(1m, balance.OtherUnavailableQuantity);
        Assert.Equal(0m, balance.AvailableQuantity);
    }

    [Fact]
    public void ApplyStocktakeIncrease_ShouldIncreaseOnlyPhysicalOnHandQuantity()
    {
        var balance = CreateBalance();
        balance.Receive(5m, Now.AddMinutes(1));
        balance.Reserve(2m, Now.AddMinutes(2));

        balance.ApplyStocktakeIncrease(3m, Now.AddMinutes(3));

        Assert.Equal(8m, balance.OnHandQuantity);
        Assert.Equal(2m, balance.ReservedQuantity);
        Assert.Equal(6m, balance.AvailableQuantity);
    }
}
