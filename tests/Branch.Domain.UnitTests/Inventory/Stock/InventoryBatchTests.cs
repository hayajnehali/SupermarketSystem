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


    [Fact]
    public void Create_ShouldRequireParentTransferLineForReceiptInstallment()
    {
        Assert.Throws<ArgumentException>(() => InventoryBatch.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 2m, 1m, false,
            sourceStockTransferReceiptLineId: Guid.NewGuid()));
    }

    [Fact]
    public void MarkFullyQuarantined_ShouldRejectPartialQuarantineAndPreserveActiveBatch()
    {
        var batch = CreateBatch();

        Assert.Throws<InvalidOperationException>(() =>
            batch.MarkFullyQuarantined(12.5m, 0m, 5m, 0m));

        Assert.Equal(InventoryBatchStatus.Active, batch.Status);
        Assert.True(batch.CanBeIssuedOn(BusinessDate));
    }

    [Fact]
    public void MarkFullyQuarantined_ShouldBlockWholeBatchOnlyWhenAllPhysicalQuantityIsQuarantined()
    {
        var batch = CreateBatch();

        batch.MarkFullyQuarantined(12.5m, 0m, 12.5m, 0m);

        Assert.Equal(InventoryBatchStatus.Quarantined, batch.Status);
        Assert.False(batch.CanBeIssuedOn(BusinessDate));
    }

    [Fact]
    public void MarkExpired_ShouldUseBranchLocalDateAndKeepExpiryDateSellable()
    {
        var batch = CreateBatch(BusinessDate, requiresExpiryTracking: true);

        Assert.Throws<InvalidOperationException>(() => batch.MarkExpired(BusinessDate));
        Assert.Equal(InventoryBatchStatus.Active, batch.Status);

        batch.MarkExpired(BusinessDate.AddDays(1));

        Assert.Equal(InventoryBatchStatus.Expired, batch.Status);
        Assert.False(batch.CanBeIssuedOn(BusinessDate.AddDays(1)));
    }

    [Fact]
    public void RestoreAfterQuarantineRelease_ShouldRestoreActiveWhenSomeQuantityIsNoLongerQuarantined()
    {
        var batch = CreateBatch();
        batch.MarkFullyQuarantined(12.5m, 0m, 12.5m, 0m);

        batch.RestoreAfterQuarantineRelease(12.5m, 4m, BusinessDate);

        Assert.Equal(InventoryBatchStatus.Active, batch.Status);
        Assert.True(batch.CanBeIssuedOn(BusinessDate));
    }

    [Fact]
    public void RestoreAfterQuarantineRelease_ShouldRemainExpiredAfterLocalExpiryDate()
    {
        var batch = CreateBatch(BusinessDate, requiresExpiryTracking: true);
        batch.MarkFullyQuarantined(12.5m, 0m, 12.5m, 0m);

        batch.RestoreAfterQuarantineRelease(12.5m, 4m, BusinessDate.AddDays(1));

        Assert.Equal(InventoryBatchStatus.Expired, batch.Status);
        Assert.False(batch.CanBeIssuedOn(BusinessDate.AddDays(1)));
    }

    [Fact]
    public void MarkDepleted_ShouldRequireAllLocationBucketsToBeZero()
    {
        var batch = CreateBatch();

        Assert.Throws<InvalidOperationException>(() =>
            batch.MarkDepleted(1m, 0m, 0m, 0m));
        Assert.Throws<InvalidOperationException>(() =>
            batch.MarkDepleted(0m, 0m, 1m, 0m));

        batch.MarkDepleted(0m, 0m, 0m, 0m);

        Assert.Equal(InventoryBatchStatus.Depleted, batch.Status);
    }

    [Fact]
    public void Close_ShouldRequireDepletedBatchAndNoOpenWorkflow()
    {
        var batch = CreateBatch();

        Assert.Throws<InvalidOperationException>(() => batch.Close(hasOpenWorkflow: false));
        batch.MarkDepleted(0m, 0m, 0m, 0m);
        Assert.Throws<InvalidOperationException>(() => batch.Close(hasOpenWorkflow: true));

        batch.Close(hasOpenWorkflow: false);

        Assert.Equal(InventoryBatchStatus.Closed, batch.Status);
        Assert.False(batch.CanBeIssuedOn(BusinessDate));
        Assert.Throws<InvalidOperationException>(() =>
            batch.MarkDepleted(0m, 0m, 0m, 0m));
    }
}


    [Fact]
    public void RestoreAfterQuarantineRelease_ShouldKeepExpiredStateWhenExpiryWasMarkedDuringQuarantine()
    {
        var batch = CreateBatch(BusinessDate, requiresExpiryTracking: true);
        batch.MarkFullyQuarantined(12.5m, 0m, 12.5m, 0m);

        batch.MarkExpired(BusinessDate.AddDays(1));
        batch.RestoreAfterQuarantineRelease(12.5m, 4m, BusinessDate.AddDays(1));

        Assert.Equal(InventoryBatchStatus.Expired, batch.Status);
        Assert.False(batch.CanBeIssuedOn(BusinessDate.AddDays(1)));
    }


    [Fact]
    public void Create_ShouldRequireTransferLineAndReceiptInstallmentTogether()
    {
        var transferLineId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => InventoryBatch.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 2m, 1m, false,
            sourceStockTransferLineId: transferLineId));

        Assert.Throws<ArgumentException>(() => InventoryBatch.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 2m, 1m, false,
            sourceStockTransferReceiptLineId: Guid.NewGuid()));
    }

    [Fact]
    public void Create_ShouldRejectMultipleReceiptOrigins()
    {
        Assert.Throws<ArgumentException>(() => InventoryBatch.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ReceivedAt, 2m, 1m, false,
            sourcePurchaseReceiptLineId: Guid.NewGuid(),
            sourceStockTransferLineId: Guid.NewGuid(),
            sourceStockTransferReceiptLineId: Guid.NewGuid()));
    }
