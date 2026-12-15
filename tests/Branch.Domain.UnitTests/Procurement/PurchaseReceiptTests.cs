using Branch.Domain.Procurement;
using Xunit;

namespace Branch.Domain.UnitTests.Procurement;

/// <summary>
/// اختبارات الاستلام الفعلي ومنع إرسال الاستلام الاستثنائي قبل موافقة Central.
/// </summary>
public sealed class PurchaseReceiptTests
{
    [Fact]
    public void ExceptionalReceipt_RequiresCentralApprovalBeforeSubmission()
    {
        var now = DateTime.UtcNow;
        var receipt = PurchaseReceipt.CreateDraft(null, Guid.NewGuid(), Guid.NewGuid(), true, "Emergency purchase", Guid.NewGuid(), now);
        receipt.AddLine(null, Guid.NewGuid(), Guid.NewGuid(), null, 3m, 1m, null);
        Assert.Throws<InvalidOperationException>(() => receipt.RecordPhysicalReceipt(now, Guid.NewGuid()));
        receipt.ApplyExceptionalApproval(Guid.NewGuid());
        receipt.RecordPhysicalReceipt(now, Guid.NewGuid());
        receipt.Submit(now);
        Assert.Equal(PurchaseReceiptStatus.Submitted, receipt.Status);
    }
    [Fact]
    public void CentralApproval_DecidesEveryLineAndCannotExceedReceivedQuantity()
    {
        var now = DateTime.UtcNow;
        var receipt = PurchaseReceipt.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, null, Guid.NewGuid(), now);
        receipt.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, 6m, 1m, null);
        receipt.RecordPhysicalReceipt(now, Guid.NewGuid()); receipt.Submit(now);
        var line = Assert.Single(receipt.Lines);
        Assert.Throws<ArgumentOutOfRangeException>(() => receipt.ApplyCentralApproval(new Dictionary<Guid, decimal> { [line.Id] = 7m }));
        receipt.ApplyCentralApproval(new Dictionary<Guid, decimal> { [line.Id] = 5m });
        Assert.Equal(PurchaseReceiptStatus.PartiallyApproved, receipt.Status);
    }
}
