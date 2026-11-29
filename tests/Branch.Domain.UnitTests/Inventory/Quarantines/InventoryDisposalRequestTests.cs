using Branch.Domain.Inventory.Quarantines;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Quarantines;

/// <summary>
/// يختبر إنشاء طلبات إتلاف المخزون وأسطرها وتطبيق قرارات Central عليها.
/// </summary>
public sealed class InventoryDisposalRequestTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ShouldGenerateIdentityAndPreserveRequestLines()
    {
        var quarantineId = Guid.NewGuid();
        var batchId = Guid.NewGuid();

        var request = InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods",
            [new InventoryDisposalRequestLineInput(quarantineId, batchId, 3m)]);

        Assert.NotEqual(Guid.Empty, request.Id);
        Assert.Equal(InventoryDisposalRequestStatus.Submitted, request.Status);
        var line = Assert.Single(request.Lines);
        Assert.Equal(quarantineId, line.InventoryQuarantineId);
        Assert.Equal(batchId, line.InventoryBatchId);
        Assert.Equal(3m, line.RequestedQuantity);
    }

    [Fact]
    public void Create_EmptyLines_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods", []));
    }

    [Fact]
    public void Create_DuplicateQuarantineLines_ShouldThrow()
    {
        var quarantineId = Guid.NewGuid();
        var batchId = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(() => InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods",
            [new InventoryDisposalRequestLineInput(quarantineId, batchId, 2m),
             new InventoryDisposalRequestLineInput(quarantineId, batchId, 1m)]));
    }

    [Fact]
    public void Request_ShouldMoveThroughReviewAndCentralApproval()
    {
        var request = CreateRequest();

        request.MarkUnderReview();
        request.ApplyCentralDecision(approved: true);

        Assert.Equal(InventoryDisposalRequestStatus.Approved, request.Status);
        Assert.Throws<InvalidOperationException>(() => request.ApplyCentralDecision(approved: false));
    }

    [Fact]
    public void Request_ShouldApplyCentralRejection()
    {
        var request = CreateRequest();

        request.ApplyCentralDecision(approved: false);

        Assert.Equal(InventoryDisposalRequestStatus.Rejected, request.Status);
    }

    private static InventoryDisposalRequest CreateRequest() =>
        InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods",
            [new InventoryDisposalRequestLineInput(Guid.NewGuid(), Guid.NewGuid(), 1m)]);
}
