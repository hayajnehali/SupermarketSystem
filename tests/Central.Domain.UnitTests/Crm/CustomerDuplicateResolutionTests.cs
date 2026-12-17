using Central.Domain.Crm;
using Xunit;

namespace Central.Domain.UnitTests.Crm;

/// <summary>
/// اختبارات دورة اعتماد ربط ملف العميل المكرر دون حذف السجلات التاريخية.
/// </summary>
public sealed class CustomerDuplicateResolutionTests
{
    [Fact]
    public void Resolution_RequiresDistinctCustomersAndApprovalBeforeCompletion()
    {
        var duplicateId = Guid.NewGuid();
        var canonicalId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        Assert.Throws<ArgumentException>(() => CustomerDuplicateResolution.Propose(duplicateId, duplicateId, "Duplicate"));

        var resolution = CustomerDuplicateResolution.Propose(duplicateId, canonicalId, "Same verified phone");
        Assert.Throws<InvalidOperationException>(() => resolution.Complete(now));
        resolution.Approve(Guid.NewGuid(), now);
        resolution.Complete(now.AddMinutes(1));
        Assert.Equal(CustomerDuplicateResolutionStatus.Completed, resolution.Status);
        Assert.Equal(duplicateId, resolution.DuplicateCustomerId);
        Assert.Equal(canonicalId, resolution.CanonicalCustomerId);
    }

    [Fact]
    public void RejectedResolution_IsTerminal()
    {
        var now = DateTime.UtcNow;
        var resolution = CustomerDuplicateResolution.Propose(Guid.NewGuid(), Guid.NewGuid(), "Not the same person");
        resolution.Reject(Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => resolution.Approve(Guid.NewGuid(), now));
        Assert.Equal(CustomerDuplicateResolutionStatus.Rejected, resolution.Status);
    }
}
