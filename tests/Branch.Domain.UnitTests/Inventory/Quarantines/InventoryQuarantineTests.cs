using Branch.Domain.Inventory.Disposals;
using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Quarantines;

/// <summary>
/// يختبر إنشاء سجلات عزل المخزون والتحقق من أسباب العزل وانتقالاتها المعتمدة وربط الإتلاف بالتنفيذ الفعلي.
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
    [InlineData(0, 5, InventoryQuarantineStatus.Disposed)]
    [InlineData(2, 3, InventoryQuarantineStatus.Active)]
    public void CompleteDisposalRequest_ShouldRequireExecutionAndReflectRemainingQuantity(
        decimal remainingQuantity,
        decimal disposedQuantity,
        InventoryQuarantineStatus expectedStatus)
    {
        var context = CreateDisposalExecution(disposedQuantity);

        context.Quarantine.CompleteDisposalRequest(context.Disposal, remainingQuantity);

        Assert.Equal(expectedStatus, context.Quarantine.Status);
    }

    [Fact]
    public void CompleteDisposalRequest_WithoutMatchingExecutionLine_ShouldThrow()
    {
        var context = CreateDisposalExecution(2m);
        var otherQuarantine = CreateQuarantine();
        otherQuarantine.MarkDisposalRequested();

        Assert.Throws<InvalidOperationException>(() =>
            otherQuarantine.CompleteDisposalRequest(context.Disposal, 0m));
    }

    [Fact]
    public void CompleteDisposalRequest_RemainingAndDisposedAboveOriginalQuantity_ShouldThrow()
    {
        var context = CreateDisposalExecution(2m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            context.Quarantine.CompleteDisposalRequest(context.Disposal, 4m));
    }

    private static (InventoryQuarantine Quarantine, InventoryDisposal Disposal) CreateDisposalExecution(
        decimal disposedQuantity)
    {
        var batch = InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, 10m, 1m, false);
        var quarantine = CreateQuarantine(batch.Id);
        var request = InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods",
            [new InventoryDisposalRequestLineInput(quarantine.Id, batch.Id, 5m)]);
        request.ApplyCentralDecision(approved: true);
        quarantine.MarkDisposalRequested();
        var disposal = InventoryDisposal.Create(
            request, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(1),
            [new InventoryDisposalLineInput(request.Lines.Single(), quarantine, batch, 5m, disposedQuantity)]);

        return (quarantine, disposal);
    }

    private static InventoryQuarantine CreateQuarantine(Guid? batchId = null) =>
        InventoryQuarantine.Create(
            batchId ?? Guid.NewGuid(), Guid.NewGuid(), 5m,
            InventoryQuarantineReason.Damaged, Guid.NewGuid(), Now);
}
