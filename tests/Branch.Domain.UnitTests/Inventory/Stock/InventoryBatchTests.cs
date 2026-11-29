using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stock;

/// <summary>
/// يختبر إنشاء الدفعات والتحقق من ثبات بيانات التكلفة ومتطلبات تاريخ الصلاحية وأهلية الصرف حسب تاريخ الفرع المحلي.
/// </summary>
public sealed class InventoryBatchTests
{
    private static readonly DateTime ReceivedAt = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessDate = new(2026, 11, 29);

    private static InventoryBatch CreateBatch(DateOnly? expiryDate = null, bool requiresExpiryTracking = false) =>
        InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt,
            12.5m, 1.275m, requiresExpiryTracking, expiryDate);

    [Fact]
    public void Create_ShouldGenerateIdentityAndPreserveOriginalCostAndQuantity()
    {
        var batch = CreateBatch();

        Assert.NotEqual(Guid.Empty, batch.Id);
        Assert.Equal(12.5m, batch.OriginalQuantity);
        Assert.Equal(1.275m, batch.UnitCost);
        Assert.Equal(InventoryBatchStatus.Active, batch.Status);
    }

    [Fact]
    public void Create_ExpiryTrackedProductWithoutExpiry_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => CreateBatch(requiresExpiryTracking: true));
    }

    [Fact]
    public void CanBeIssuedOn_ShouldAllowBatchThroughItsExpiryDate()
    {
        var batch = CreateBatch(BusinessDate, requiresExpiryTracking: true);

        Assert.True(batch.CanBeIssuedOn(BusinessDate));
    }

    [Fact]
    public void CanBeIssuedOn_ShouldRejectBatchAfterItsExpiryDate()
    {
        var batch = CreateBatch(BusinessDate.AddDays(-1), requiresExpiryTracking: true);

        Assert.False(batch.CanBeIssuedOn(BusinessDate));
    }

    [Fact]
    public void CanBeIssuedOn_ShouldAllowNonExpiryTrackedBatch()
    {
        var batch = CreateBatch();

        Assert.True(batch.CanBeIssuedOn(BusinessDate));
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
