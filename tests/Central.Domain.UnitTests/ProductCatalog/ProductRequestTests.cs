using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات طلب المنتج المركزي وأزواج النصوص المترجمة وسجل القرار.
/// </summary>
public sealed class ProductRequestTests
{
    [Fact]
    public void Request_RequiresLinesAndCentralReceiptBeforeDecision()
    {
        var now = DateTime.UtcNow;
        var request = ProductRequest.Receive(Guid.NewGuid(), Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => request.MarkReceivedAtCentral(now));
        request.AddReceivedLine(null, "منتج", "Product");
        request.MarkReceivedAtCentral(now);
        request.Decide(ProductRequestDecisionType.Approve, "Approved", Guid.NewGuid(), now);
        Assert.Equal(ProductRequestStatus.Approved, request.Status);
        Assert.Single(request.Decisions);
    }
    [Fact]
    public void RequestLine_RejectsIncompleteOptionalLocalizedPairs()
    {
        var request = ProductRequest.Receive(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => request.AddReceivedLine(null, "منتج", "Product", "وصف", null));
    }
    [Fact]
    public void TerminalDecision_CannotBeReplaced()
    {
        var now = DateTime.UtcNow; var request = ProductRequest.Receive(Guid.NewGuid(), Guid.NewGuid(), now);
        request.AddReceivedLine(null, "منتج", "Product"); request.MarkReceivedAtCentral(now);
        request.Decide(ProductRequestDecisionType.Reject, "Not valid", Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => request.Decide(ProductRequestDecisionType.Approve, "Changed", Guid.NewGuid(), now));
    }
}
