using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>اختبارات طلب المنتج المركزي: أزواج الحقول المترجمة وسجل القرار وحالة الطلب.</summary>
public sealed class ProductRequestTests
{
    [Fact]
    public void Request_RequiresLinesAndCentralReceiptBeforeDecision()
    {
        var now = DateTime.UtcNow;
        var request = ProductRequest.Receive(Guid.NewGuid(), Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => request.Decide(ProductRequestDecisionType.Approve, "Approved", Guid.NewGuid(), now));
        request.AddReceivedLine(null, "منتج", "Product");
        Assert.Throws<InvalidOperationException>(() => request.Decide(ProductRequestDecisionType.Approve, "Approved", Guid.NewGuid(), now));
        request.MarkReceivedAtCentral(now);
        request.Decide(ProductRequestDecisionType.Approve, "Approved", Guid.NewGuid(), now);
        Assert.Equal(ProductRequestStatus.Approved, request.Status);
        Assert.Single(request.Decisions);
    }
    [Fact]
    public void ProductRequestLine_RejectsIncompleteOptionalLocalizedPairs()
        => Assert.Throws<ArgumentException>(() => ProductRequestLine.Create(null, "منتج", "Product", "وصف", null, null, null, null, null, null, null, null));
    [Fact]
    public void Request_DoesNotAllowDuplicateDecisionAfterTerminalStatus()
    {
        var now = DateTime.UtcNow;
        var request = ProductRequest.Receive(Guid.NewGuid(), Guid.NewGuid(), now);
        request.AddReceivedLine(null, "منتج", "Product");
        request.MarkReceivedAtCentral(now);
        request.Decide(ProductRequestDecisionType.Reject, "Not valid", Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => request.Decide(ProductRequestDecisionType.Approve, "Changed", Guid.NewGuid(), now));
    }
}
