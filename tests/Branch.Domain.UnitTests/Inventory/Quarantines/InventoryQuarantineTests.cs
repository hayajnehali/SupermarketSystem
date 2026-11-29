using Branch.Domain.Inventory.Quarantines;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Quarantines;

/// <summary>
/// يختبر إنشاء سجلات عزل المخزون والتحقق من أسباب العزل وانتقالاتها المعتمدة.
/// </summary>
public sealed class InventoryQuarantineTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ShouldGenerateIdentityAndStartActive()
    {
        var quarantine = InventoryQuarantine.Create(
            Guid.NewGuid(), Guid.NewGuid(), 5m, InventoryQuarantineReason.Damaged, Guid.NewGuid(), Now);

        Assert.NotEqual(Guid.Empty, quarantine.Id);
        Assert.Equal(5m, quarantine.Quantity);
        Assert.Equal(InventoryQuarantineStatus.Active, quarantine.Status);
    }

    [Fact]
    public void Create_OtherReasonWithoutDescription_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => InventoryQuarantine.Create(
            Guid.NewGuid(), Guid.NewGuid(), 1m, InventoryQuarantineReason.Other, Guid.NewGuid(), Now));
    }

    [Fact]
    public void ReleaseToSellable_ShouldMoveActiveQuarantineToReleased()
    {
        var quarantine = CreateQuarantine();

        quarantine.ReleaseToSellable();

        Assert.Equal(InventoryQuarantineStatus.ReleasedToSellable, quarantine.Status);
        Assert.Throws<InvalidOperationException>(() => quarantine.MarkDisposalRequested());
    }

    [Fact]
    public void RejectedDisposalRequest_ShouldReturnQuarantineToActive()
    {
        var quarantine = CreateQuarantine();
        quarantine.MarkDisposalRequested();

        quarantine.RejectDisposalRequest();

        Assert.Equal(InventoryQuarantineStatus.Active, quarantine.Status);
    }

    [Theory]
    [InlineData(0, InventoryQuarantineStatus.Disposed)]
    [InlineData(2, InventoryQuarantineStatus.Active)]
    public void CompleteDisposalRequest_ShouldReflectRemainingQuarantinedQuantity(
        decimal remainingQuantity,
        InventoryQuarantineStatus expectedStatus)
    {
        var quarantine = CreateQuarantine();
        quarantine.MarkDisposalRequested();

        quarantine.CompleteDisposalRequest(remainingQuantity);

        Assert.Equal(expectedStatus, quarantine.Status);
    }

    [Fact]
    public void CompleteDisposalRequest_MoreThanOriginalQuantity_ShouldThrow()
    {
        var quarantine = CreateQuarantine();
        quarantine.MarkDisposalRequested();

        Assert.Throws<ArgumentOutOfRangeException>(() => quarantine.CompleteDisposalRequest(6m));
    }

    private static InventoryQuarantine CreateQuarantine() =>
        InventoryQuarantine.Create(
            Guid.NewGuid(), Guid.NewGuid(), 5m, InventoryQuarantineReason.Damaged, Guid.NewGuid(), Now);
}
