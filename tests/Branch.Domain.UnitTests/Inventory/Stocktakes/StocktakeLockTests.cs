using Branch.Domain.Inventory.Stocktakes;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stocktakes;

/// <summary>
/// يختبر نطاق قفل الجرد وتداخل النطاقات واستمراره حتى تحريره بأمر مركزي، مع جعل إعادة التحرير آمنة.
/// </summary>
public sealed class StocktakeLockTests
{
    private static readonly DateTime LockedAt = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ShouldPreserveProductAndOptionalLocationScope()
    {
        var productId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        var stocktakeLock = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt, locationId);

        Assert.NotEqual(Guid.Empty, stocktakeLock.Id);
        Assert.Equal(productId, stocktakeLock.ProductId);
        Assert.Equal(locationId, stocktakeLock.WarehouseLocationId);
        Assert.True(stocktakeLock.IsActive);
    }

    [Fact]
    public void ConflictsWith_ShouldDetectSameProductAndSameLocation()
    {
        var productId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        var first = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt, locationId);
        var second = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt.AddMinutes(1), locationId);

        Assert.True(first.ConflictsWith(second));
    }

    [Fact]
    public void ConflictsWith_ShouldTreatNullLocationAsAllProductLocations()
    {
        var productId = Guid.NewGuid();
        var allLocations = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt);
        var oneLocation = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt.AddMinutes(1), Guid.NewGuid());

        Assert.True(allLocations.ConflictsWith(oneLocation));
        Assert.True(oneLocation.ConflictsWith(allLocations));
    }

    [Fact]
    public void ConflictsWith_ShouldAllowDifferentLocationsOrProducts()
    {
        var productId = Guid.NewGuid();
        var first = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt, Guid.NewGuid());
        var otherLocation = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt, Guid.NewGuid());
        var otherProduct = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), LockedAt);

        Assert.False(first.ConflictsWith(otherLocation));
        Assert.False(first.ConflictsWith(otherProduct));
    }

    [Fact]
    public void ConflictsWith_ShouldIgnoreReleasedLocks()
    {
        var productId = Guid.NewGuid();
        var first = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt);
        var second = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), productId, LockedAt);
        first.Release(LockedAt.AddMinutes(1));

        Assert.False(first.ConflictsWith(second));
    }

    [Fact]
    public void Release_ShouldBeIdempotentAndKeepFirstReleaseTime()
    {
        var stocktakeLock = StocktakeLock.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), LockedAt);
        var firstRelease = LockedAt.AddMinutes(10);

        stocktakeLock.Release(firstRelease);
        stocktakeLock.Release(firstRelease.AddMinutes(5));

        Assert.False(stocktakeLock.IsActive);
        Assert.Equal(firstRelease, stocktakeLock.ReleasedAtUtc);
    }
}
