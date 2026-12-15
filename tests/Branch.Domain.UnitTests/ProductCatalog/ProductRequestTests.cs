using Branch.Domain.ProductCatalog;
using Xunit;

namespace Branch.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات إنشاء طلب المنتج في الفرع وإرسال الاقتراح واستقبال قرار Central دون إنشاء منتج محلي.
/// </summary>
public sealed class ProductRequestTests
{
    [Fact]
    public void ProductRequest_RequiresProposalLineAndLocksItAfterSubmission()
    {
        var now = DateTime.UtcNow;
        var request = ProductRequest.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => request.Submit(now));
        request.AddLine(null, "منتج", "Product");
        request.Submit(now);
        Assert.Throws<InvalidOperationException>(() => request.AddLine(null, "منتج آخر", "Another product"));
        request.ApplyCentralStatus(ProductRequestStatus.UnderReview);
        request.ApplyCentralStatus(ProductRequestStatus.Approved);
        Assert.Equal(ProductRequestStatus.Approved, request.Status);
    }
    [Fact]
    public void ProductRequest_RejectsIncompleteLocalizedValues()
    {
        var request = ProductRequest.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => request.AddLine(null, "منتج", "Product", "وصف", null));
    }
}
