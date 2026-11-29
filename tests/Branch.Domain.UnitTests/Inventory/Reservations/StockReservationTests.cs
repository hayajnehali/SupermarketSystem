using Branch.Domain.Inventory.Reservations;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Reservations;

/// <summary>
/// يختبر دورة حجز المخزون والتحقق من أن كل تخصيص يشير إلى دفعة وموقع ومستودع فعليين صالحين للبيع.
/// </summary>
public sealed class StockReservationTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BranchBusinessDate = new(2026, 11, 29);

    private static StockReservation CreatePending()
    {
        var productId = Guid.NewGuid();
        var baseUnitId = Guid.NewGuid();
        return StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            productId, baseUnitId, baseUnitId, 5m, 1m, null, Now, Guid.NewGuid());
    }

    private static StockReservationAllocationInput CreateAllocation(
        StockReservation reservation,
        decimal quantity,
        Guid? batchProductId = null,
        Guid? batchUnitId = null,
        Guid? batchWarehouseId = null,
        DateOnly? expiryDate = null,
        bool sellableLocation = true,
        bool deactivateLocation = false,
        bool deactivateWarehouse = false)
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        var locationId = warehouse.AddLocation(
            "FLOOR",
            "Sales floor",
            WarehouseLocationType.SalesFloor,
            sellableLocation);

        var location = warehouse.Locations.Single();
        if (deactivateLocation)
            warehouse.DeactivateLocation(locationId);
        if (deactivateWarehouse)
            warehouse.Deactivate();

        var batch = InventoryBatch.Create(
            batchProductId ?? reservation.ProductId,
            batchUnitId ?? reservation.ProductUnitId,
            batchWarehouseId ?? warehouse.Id,
            Now,
            originalQuantity: 20m,
            unitCost: 1m,
            requiresExpiryTracking: expiryDate.HasValue,
            expiryDate: expiryDate);

        return new StockReservationAllocationInput(batch, warehouse, location, quantity);
    }

    [Fact]
    public void Accept_ShouldRequireFullAllocationAndPreserveActualBatchAndLocationIds()
    {
        var reservation = CreatePending();
        var first = CreateAllocation(reservation, 2m);
        var second = CreateAllocation(reservation, 3m);

        Assert.Throws<InvalidOperationException>(() => reservation.Accept([first with { AllocatedQuantity = 4m }],
            Now.AddMinutes(1), BranchBusinessDate));

        reservation.Accept([first, second], Now.AddMinutes(1), BranchBusinessDate);

        Assert.Equal(StockReservationStatus.Accepted, reservation.Status);
        Assert.Equal(5m, reservation.Allocations.Sum(x => x.AllocatedQuantity));
        Assert.Equal(first.Batch.Id, reservation.Allocations.First().InventoryBatchId);
        Assert.Equal(first.Location.Id, reservation.Allocations.First().WarehouseLocationId);
    }

    [Fact]
    public void Accept_ShouldRejectBatchForDifferentProduct()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, batchProductId: Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
        Assert.Equal(StockReservationStatus.Pending, reservation.Status);
        Assert.Empty(reservation.Allocations);
    }

    [Fact]
    public void Accept_ShouldRejectBatchForDifferentProductUnit()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, batchUnitId: Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldRejectBatchFromDifferentWarehouseThanAllocationLocation()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, batchWarehouseId: Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldRejectInactiveWarehouse()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, deactivateWarehouse: true);

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldRejectInactiveLocation()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, deactivateLocation: true);

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldRejectNonSellableLocation()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, sellableLocation: false);

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldRejectBatchExpiredBeforeBranchLocalBusinessDate()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, expiryDate: BranchBusinessDate.AddDays(-1));

        Assert.Throws<InvalidOperationException>(() =>
            reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate));
    }

    [Fact]
    public void Accept_ShouldAllowBatchThroughItsExpiryDateInBranchLocalTime()
    {
        var reservation = CreatePending();
        var allocation = CreateAllocation(reservation, 5m, expiryDate: BranchBusinessDate);

        reservation.Accept([allocation], Now.AddMinutes(1), BranchBusinessDate);

        Assert.Equal(StockReservationStatus.Accepted, reservation.Status);
    }

    [Fact]
    public void AcceptedReservation_ShouldNotBeReleasedByLocalExpiryWithoutCentralReason()
    {
        var reservation = CreatePending();
        reservation.Accept(
            [CreateAllocation(reservation, 5m)],
            Now.AddMinutes(1),
            BranchBusinessDate);

        reservation.Release(StockReservationReleaseReason.CentralCommand, Now.AddMinutes(2));

        Assert.Equal(StockReservationStatus.Released, reservation.Status);
        Assert.Equal(StockReservationReleaseReason.CentralCommand, reservation.ReleaseReason);
    }

    [Fact]
    public void PaymentExpiryCommand_ShouldMarkReservationExpired()
    {
        var reservation = CreatePending();
        reservation.Accept(
            [CreateAllocation(reservation, 5m)],
            Now.AddMinutes(1),
            BranchBusinessDate);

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
            [CreateAllocation(reservation, 5m)],
            Now.AddMinutes(1),
            BranchBusinessDate);

        reservation.Release(StockReservationReleaseReason.FulfillmentComplete, Now.AddMinutes(2));

        Assert.Equal(StockReservationStatus.Consumed, reservation.Status);
        Assert.Equal(StockReservationReleaseReason.FulfillmentComplete, reservation.ReleaseReason);
        Assert.Equal(Now.AddMinutes(2), reservation.ReleasedAtUtc);
    }


    [Fact]
    public void CreatePending_ShouldConvertCommercialQuantityToInventoryBaseUnitAndKeepSnapshot()
    {
        var productId = Guid.NewGuid();
        var baseUnitId = Guid.NewGuid();
        var boxUnitId = Guid.NewGuid();
        var effectiveFrom = Now.AddDays(-10);

        var reservation = StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            productId, baseUnitId, boxUnitId,
            requestedQuantity: 2m,
            baseUnitConversionFactorSnapshot: 6m,
            conversionEffectiveFromUtc: effectiveFrom,
            requestedAtUtc: Now,
            operationId: Guid.NewGuid());

        Assert.Equal(baseUnitId, reservation.ProductUnitId);
        Assert.Equal(boxUnitId, reservation.RequestedProductUnitId);
        Assert.Equal(2m, reservation.RequestedQuantity);
        Assert.Equal(6m, reservation.BaseUnitConversionFactorSnapshot);
        Assert.Equal(effectiveFrom, reservation.ConversionEffectiveFromUtc);
        Assert.Equal(12m, reservation.Quantity);

        reservation.Accept([CreateAllocation(reservation, 12m)], Now.AddMinutes(1), BranchBusinessDate);

        Assert.Equal(12m, reservation.Allocations.Sum(x => x.AllocatedQuantity));
    }

    [Fact]
    public void CreatePending_ShouldRoundConvertedQuantityAwayFromZeroToThreeDecimals()
    {
        var productId = Guid.NewGuid();
        var baseUnitId = Guid.NewGuid();
        var sellingUnitId = Guid.NewGuid();

        var reservation = StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            productId, baseUnitId, sellingUnitId,
            requestedQuantity: 0.001m,
            baseUnitConversionFactorSnapshot: 0.5m,
            conversionEffectiveFromUtc: Now.AddDays(-1),
            requestedAtUtc: Now,
            operationId: Guid.NewGuid());

        Assert.Equal(0.001m, reservation.Quantity);
    }

    [Fact]
    public void CreatePending_ShouldRejectNonBaseUnitWithoutEffectiveConversion()
    {
        Assert.Throws<ArgumentException>(() => StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            2m, 6m, null, Now, Guid.NewGuid()));
    }

    [Fact]
    public void CreatePending_ShouldRejectFutureDatedConversion()
    {
        Assert.Throws<ArgumentException>(() => StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            2m, 6m, Now.AddSeconds(1), Now, Guid.NewGuid()));
    }

    [Fact]
    public void CreatePending_ShouldRejectNonUnitFactorForBaseUnitRequest()
    {
        var baseUnitId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => StockReservation.CreatePending(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), baseUnitId, baseUnitId,
            2m, 6m, null, Now, Guid.NewGuid()));
    }
}
