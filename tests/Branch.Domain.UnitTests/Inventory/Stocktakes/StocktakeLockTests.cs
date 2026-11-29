using Branch.Domain.Inventory.Stocktakes;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stocktakes;

/// <summary>
/// يختبر نطاق قفل الجرد واستمراره حتى تحريره بأمر مركزي، مع جعل إعادة التحرير آمنة.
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
