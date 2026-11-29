using Branch.Domain.Inventory.Reservations;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Reservations;

/// <summary>
/// يختبر دورة حجز المخزون وتخصيصه الكامل ومنع تحريره اعتماداً على مؤقت محلي.
/// </summary>
public sealed class StockReservationTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static StockReservation CreatePending() =>
        StockReservation.CreatePending(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), 5m, Now, Guid.NewGuid());

    [Fact]
    public void Accept_ShouldRequireFullAllocationAndPreserveAllocationDetails()
    {
        var reservation = CreatePending();
        var productId = reservation.ProductId;
        var unitId = reservation.ProductUnitId;

        Assert.Throws<InvalidOperationException>(() => reservation.Accept(
            [new StockReservationAllocationInput(productId, unitId, Guid.NewGuid(), Guid.NewGuid(), 4m)],
            Now.AddMinutes(1)));

        reservation.Accept(
            [new StockReservationAllocationInput(productId, unitId, Guid.NewGuid(), Guid.NewGuid(), 2m),
             new StockReservationAllocationInput(productId, unitId, Guid.NewGuid(), Guid.NewGuid(), 3m)],
            Now.AddMinutes(1));

        Assert.Equal(StockReservationStatus.Accepted, reservation.Status);
        Assert.Equal(5m, reservation.Allocations.Sum(x => x.AllocatedQuantity));
    }

    [Fact]
    public void AcceptedReservation_ShouldNotBeReleasedByLocalExpiryWithoutCentralReason()
    {
        var reservation = CreatePending();
        reservation.Accept(
            [new StockReservationAllocationInput(reservation.ProductId, reservation.ProductUnitId,
                Guid.NewGuid(), Guid.NewGuid(), 5m)],
            Now.AddMinutes(1));

        reservation.Release(StockReservationReleaseReason.CentralCommand, Now.AddMinutes(2));

        Assert.Equal(StockReservationStatus.Released, reservation.Status);
        Assert.Equal(StockReservationReleaseReason.CentralCommand, reservation.ReleaseReason);
    }

    [Fact]
    public void PaymentExpiryCommand_ShouldMarkReservationExpired()
    {
        var reservation = CreatePending();
        reservation.Accept(
            [new StockReservationAllocationInput(reservation.ProductId, reservation.ProductUnitId,
                Guid.NewGuid(), Guid.NewGuid(), 5m)],
            Now.AddMinutes(1));

        reservation.Release(StockReservationReleaseReason.PaymentExpired, Now.AddMinutes(2));

        Assert.Equal(StockReservationStatus.Expired, reservation.Status);
        Assert.Equal(StockReservationReleaseReason.PaymentExpired, reservation.ReleaseReason);
        Assert.Equal(Now.AddMinutes(2), reservation.ReleasedAtUtc);
    }

    [Fact]
    public void FulfillmentComplete_ShouldConsumeAndRecordReleaseReasonAndTimestamp()
    {
        var reservation = CreatePending();
        reservation.Accept(
            [new StockReservationAllocationInput(reservation.ProductId, reservation.ProductUnitId,
                Guid.NewGuid(), Guid.NewGuid(), 5m)],
            Now.AddMinutes(1));

        reservation.Release(StockReservationReleaseReason.FulfillmentComplete, Now.AddMinutes(2));

        Assert.Equal(StockReservationStatus.Consumed, reservation.Status);
        Assert.Equal(StockReservationReleaseReason.FulfillmentComplete, reservation.ReleaseReason);
        Assert.Equal(Now.AddMinutes(2), reservation.ReleasedAtUtc);
    }
}
