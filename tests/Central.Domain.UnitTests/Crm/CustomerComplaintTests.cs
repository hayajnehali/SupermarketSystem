using Central.Domain.Crm;
using Xunit;

namespace Central.Domain.UnitTests.Crm;

/// <summary>
/// اختبارات إسناد الشكوى وسجل الإجراءات وانتقالات الانتظار والحل والإغلاق وإعادة الفتح.
/// </summary>
public sealed class CustomerComplaintTests
{
    [Fact]
    public void Complaint_AssignmentHistoryIsPreservedAndOnlyOneAssignmentIsActive()
    {
        var now = DateTime.UtcNow;
        var complaint = CustomerComplaint.Create("CMP-1", Guid.NewGuid(), null, CustomerComplaintCategory.Other,
            "Customer feedback", Guid.NewGuid(), now);
        complaint.Assign(Guid.NewGuid(), Guid.NewGuid(), now);
        complaint.Assign(Guid.NewGuid(), Guid.NewGuid(), now.AddMinutes(1), "Reassignment");
        Assert.Equal(2, complaint.Assignments.Count);
        Assert.Single(complaint.Assignments.Where(x => !x.UnassignedAtUtc.HasValue));
    }
    [Fact]
    public void Complaint_MustBeResolvedBeforeClose_AndCanBeReopened()
    {
        var now = DateTime.UtcNow;
        var complaint = CustomerComplaint.Create("CMP-2", Guid.NewGuid(), null, CustomerComplaintCategory.DeliveryOrPickup,
            "Late delivery", Guid.NewGuid(), now);
        complaint.Assign(Guid.NewGuid(), Guid.NewGuid(), now);
        complaint.BeginWork(Guid.NewGuid(), now.AddMinutes(1));
        complaint.WaitForCustomer("Need details", Guid.NewGuid(), now.AddMinutes(2));
        complaint.Resume(Guid.NewGuid(), now.AddMinutes(3));
        complaint.Resolve("Resolved", Guid.NewGuid(), now.AddMinutes(4));
        Assert.Throws<InvalidOperationException>(() => complaint.BeginWork(Guid.NewGuid(), now.AddMinutes(5)));
        complaint.Close(Guid.NewGuid(), now.AddMinutes(5));
        complaint.Reopen("Customer reopened", Guid.NewGuid(), now.AddMinutes(6));
        Assert.Equal(CustomerComplaintStatus.Assigned, complaint.Status);
        Assert.Null(complaint.ClosedAtUtc);
    }
}
