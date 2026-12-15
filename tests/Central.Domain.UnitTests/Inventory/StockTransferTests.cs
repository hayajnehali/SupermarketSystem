using Central.Domain.Inventory;
using Xunit;

namespace Central.Domain.UnitTests.Inventory;

/// <summary>
/// اختبارات موافقات التحويل والإرسال والاستلام على دفعات ومنع تجاوز الكمية المرسلة.
/// </summary>
public sealed class StockTransferTests
{
    [Fact]
    public void Transfer_SupportsMultipleReceiptInstallments_AndClosesOnlyAfterCompleteReceipt()
    {
        var now = DateTime.UtcNow;
        var transfer = StockTransfer.Create("TR-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now, "Branch replenishment", Guid.NewGuid());
        transfer.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, 2m);
        var line = Assert.Single(transfer.Lines);
        transfer.Approve(Guid.NewGuid(), now, new Dictionary<Guid, decimal> { [line.Id] = 10m }, Guid.NewGuid());
        transfer.Dispatch(Guid.NewGuid(), now, new Dictionary<Guid, decimal> { [line.Id] = 10m }, Guid.NewGuid(), Guid.NewGuid());
        var receiptAuthorization1 = Guid.NewGuid();
        transfer.AuthorizeReceipt(Guid.NewGuid(), receiptAuthorization1, now, Guid.NewGuid());
        transfer.RecordReceiptInstallment(line.Id, Guid.NewGuid(), receiptAuthorization1, 4m, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), now, Guid.NewGuid());
        Assert.Equal(StockTransferStatus.PartiallyReceived, transfer.Status);
        var receiptAuthorization2 = Guid.NewGuid();
        transfer.AuthorizeReceipt(Guid.NewGuid(), receiptAuthorization2, now, Guid.NewGuid());
        transfer.RecordReceiptInstallment(line.Id, Guid.NewGuid(), receiptAuthorization2, 6m, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), now, Guid.NewGuid());
        Assert.Equal(StockTransferStatus.Received, transfer.Status);
        transfer.Close(Guid.NewGuid(), now, Guid.NewGuid());
        Assert.Equal(StockTransferStatus.Closed, transfer.Status);
    }
    [Fact]
    public void Transfer_RejectsSameBranchAndReceiptBeyondDispatchedQuantity()
    {
        var branch = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => StockTransfer.Create("TR-1", branch, branch, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Reason", Guid.NewGuid()));
        var now = DateTime.UtcNow;
        var transfer = StockTransfer.Create("TR-2", branch, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now, "Reason", Guid.NewGuid());
        transfer.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, 1m);
        var line = Assert.Single(transfer.Lines);
        transfer.Approve(Guid.NewGuid(), now, new Dictionary<Guid, decimal> { [line.Id] = 5m }, Guid.NewGuid());
        transfer.Dispatch(Guid.NewGuid(), now, new Dictionary<Guid, decimal> { [line.Id] = 3m }, Guid.NewGuid(), Guid.NewGuid());
        var authorization = Guid.NewGuid();
        transfer.AuthorizeReceipt(Guid.NewGuid(), authorization, now, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => transfer.RecordReceiptInstallment(line.Id, Guid.NewGuid(), authorization, 4m,
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now, Guid.NewGuid()));
    }
}
