using Branch.Domain.Inventory.Disposals;
using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Disposals;

/// <summary>
/// يختبر إنشاء واقعة الإتلاف بعد موافقة Central والتحقق من ربطها بالطلب والعزل والدفعة والكميات والتكلفة الفعلية.
/// </summary>
public sealed class InventoryDisposalTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static (InventoryDisposalRequest Request, InventoryDisposalRequestLine RequestLine,
        InventoryQuarantine Quarantine, InventoryBatch Batch) CreateApprovedContext()
    {
        var batch = InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, 10m, 2.75m, false);
        var quarantine = InventoryQuarantine.Create(
            batch.Id, Guid.NewGuid(), 5m, InventoryQuarantineReason.Damaged, Guid.NewGuid(), Now);
        var request = InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Damaged goods",
            [new InventoryDisposalRequestLineInput(quarantine.Id, batch.Id, 4m)]);
        request.ApplyCentralDecision(approved: true);
        quarantine.MarkDisposalRequested();

        return (request, request.Lines.Single(), quarantine, batch);
    }

    [Fact]
    public void Create_ShouldPersistApprovedExecutionAndDeriveBatchCost()
    {
        var context = CreateApprovedContext();

        var disposal = InventoryDisposal.Create(
            context.Request, Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(1),
            [new InventoryDisposalLineInput(context.RequestLine, context.Quarantine, context.Batch, 3m, 2m)],
            "evidence/object-key");
        var line = Assert.Single(disposal.Lines);

        Assert.NotEqual(Guid.Empty, disposal.Id);
        Assert.Equal(context.Request.Id, disposal.InventoryDisposalRequestId);
        Assert.Equal(context.Batch.Id, line.InventoryBatchId);
        Assert.Equal(context.Quarantine.Id, line.InventoryQuarantineId);
        Assert.Equal(2m, line.DisposedQuantity);
        Assert.Equal(context.Batch.UnitCost, line.UnitCostSnapshot);
    }

    [Fact]
    public void Create_ShouldRejectExecutionWithoutCentralApproval()
    {
        var context = CreateApprovedContext();
        var pending = InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Pending",
            [new InventoryDisposalRequestLineInput(Guid.NewGuid(), Guid.NewGuid(), 1m)]);

        Assert.Throws<InvalidOperationException>(() => InventoryDisposal.Create(
            pending, Guid.NewGuid(), Guid.NewGuid(), Now,
            [new InventoryDisposalLineInput(context.RequestLine, context.Quarantine, context.Batch, 2m, 1m)]));
    }

    [Fact]
    public void Create_ShouldRejectBatchOrQuarantineMismatch()
    {
        var context = CreateApprovedContext();
        var otherBatch = InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, 1m, 1m, false);

        Assert.Throws<InvalidOperationException>(() => InventoryDisposal.Create(
            context.Request, Guid.NewGuid(), Guid.NewGuid(), Now,
            [new InventoryDisposalLineInput(context.RequestLine, context.Quarantine, otherBatch, 2m, 1m)]));
    }

    [Fact]
    public void Create_ShouldRejectDisposedQuantityAboveCentralApproval()
    {
        var context = CreateApprovedContext();

        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryDisposal.Create(
            context.Request, Guid.NewGuid(), Guid.NewGuid(), Now,
            [new InventoryDisposalLineInput(context.RequestLine, context.Quarantine, context.Batch, 1m, 2m)]));
    }

    [Fact]
    public void Create_ShouldRejectRequestLineFromAnotherRequest()
    {
        var context = CreateApprovedContext();
        var otherRequest = InventoryDisposalRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), Now, "Other request",
            [new InventoryDisposalRequestLineInput(Guid.NewGuid(), Guid.NewGuid(), 1m)]);
        otherRequest.ApplyCentralDecision(approved: true);

        Assert.Throws<InvalidOperationException>(() => InventoryDisposal.Create(
            otherRequest, Guid.NewGuid(), Guid.NewGuid(), Now,
            [new InventoryDisposalLineInput(context.RequestLine, context.Quarantine, context.Batch, 2m, 1m)]));
    }
}
