using Branch.Domain.Procurement;
using Xunit;

namespace Branch.Domain.UnitTests.Procurement;

/// <summary>
/// اختبارات إرسال طلب الشراء وقفل بنوده وترك قرار الاعتماد لـCentral.
/// </summary>
public sealed class PurchaseRequestTests
{
    [Fact]
    public void Submit_RequiresLine_AndLocksStructureUntilCentralDecision()
    {
        var request = PurchaseRequest.CreateDraft(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => request.Submit(DateTime.UtcNow));
        request.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m);
        request.Submit(DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => request.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m));
        request.MarkUnderReview();
        request.ApplyCentralDecision(PurchaseRequestStatus.Approved);
        Assert.Equal(PurchaseRequestStatus.Approved, request.Status);
    }
}
