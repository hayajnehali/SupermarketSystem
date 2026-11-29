using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stock;

/// <summary>
/// يختبر إنشاء الدفعات والتحقق من ثبات بيانات التكلفة ومتطلبات تاريخ الصلاحية.
/// </summary>
public sealed class InventoryBatchTests
{
    private static readonly DateTime ReceivedAt = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ShouldGenerateIdentityAndPreserveOriginalCostAndQuantity()
    {
        var batch = InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 12.5m, 1.275m, false);

        Assert.NotEqual(Guid.Empty, batch.Id);
        Assert.Equal(12.5m, batch.OriginalQuantity);
        Assert.Equal(1.275m, batch.UnitCost);
        Assert.Equal(InventoryBatchStatus.Active, batch.Status);
    }

    [Fact]
    public void Create_ExpiryTrackedProductWithoutExpiry_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 1m, 0m, true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveOriginalQuantity_ShouldThrow(decimal quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, quantity, 0m, false));
    }
}
