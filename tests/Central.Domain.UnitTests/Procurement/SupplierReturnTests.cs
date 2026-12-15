using Central.Domain.Procurement;
using Xunit;

namespace Central.Domain.UnitTests.Procurement;

/// <summary>
/// اختبارات اعتماد إرجاع المورد قبل التحضير والتسليم، والتحقق من تفاصيل سبب Other والتسوية.
/// </summary>
public sealed class SupplierReturnTests
{
    [Fact]
    public void SupplierReturn_RequiresCentralApprovalBeforeBranchHandoverAndSettlement()
    {
        var now = DateTime.UtcNow;
        var supplierReturn = SupplierReturn.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now);
        supplierReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2m, 1m, SupplierReturnReason.Damaged);
        supplierReturn.BeginReview();
        Assert.Throws<InvalidOperationException>(() => supplierReturn.RecordBranchEvent(SupplierReturnEventType.Prepared, Guid.NewGuid(), now));
        supplierReturn.Approve(Guid.NewGuid(), now, "Supplier agreement #1");
        supplierReturn.RecordBranchEvent(SupplierReturnEventType.Prepared, Guid.NewGuid(), now);
        supplierReturn.RecordBranchEvent(SupplierReturnEventType.HandedOver, Guid.NewGuid(), now);
        supplierReturn.Settle(SupplierReturnCompensationMethod.Refund, 2m, "REF-1", now, Guid.NewGuid());
        supplierReturn.Close();
        Assert.Equal(SupplierReturnStatus.Closed, supplierReturn.Status);
    }
    [Fact]
    public void SupplierReturn_OtherReasonRequiresDetails()
    {
        var supplierReturn = SupplierReturn.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => supplierReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1m, 1m, SupplierReturnReason.Other));
    }
}
