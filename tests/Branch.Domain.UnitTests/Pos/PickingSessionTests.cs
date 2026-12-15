using Branch.Domain.Pos.Fulfillment;
using Xunit;

namespace Branch.Domain.UnitTests.Pos;

/// <summary>
/// اختبارات مطابقة الباركود ومنع المنتج البديل وإغلاق جلسة الالتقاط بعد حسم كل البنود.
/// </summary>
public sealed class PickingSessionTests
{
    [Fact]
    public void MatchingBarcode_PicksOrderedProduct_AndMismatchCannotReplaceIt()
    {
        var now = DateTime.UtcNow;
        var product = Guid.NewGuid();
        var session = PickingSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        session.AddLine(Guid.NewGuid(), product, 2m);
        session.StartWork();
        var line = Assert.Single(session.Lines);
        Assert.Equal(BarcodeScanResult.Mismatch, session.RecordScan(line.Id, "BAD-1", Guid.NewGuid(), 1m, Guid.NewGuid(), now));
        Assert.Equal(0m, line.PickedQuantity);
        Assert.Equal(BarcodeScanResult.Match, session.RecordScan(line.Id, "GOOD-1", product, 2m, Guid.NewGuid(), now));
        Assert.Equal(product, line.PickedProductId);
        session.Complete(now);
        Assert.Equal(PickingSessionStatus.Completed, session.Status);
    }
    [Fact]
    public void PickingSession_CannotCompleteWithPendingLines()
    {
        var now = DateTime.UtcNow;
        var session = PickingSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        session.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m);
        session.StartWork();
        Assert.Throws<InvalidOperationException>(() => session.Complete(now));
    }
}
