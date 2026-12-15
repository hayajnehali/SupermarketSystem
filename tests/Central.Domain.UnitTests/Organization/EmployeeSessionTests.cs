using Central.Domain.Organization;
using Xunit;

namespace Central.Domain.UnitTests.Organization;

/// <summary>
/// اختبارات مهلة الخمول وسقف التحقق المركزي 24 ساعة وعدم تمديدهما بنشاط محلي فقط.
/// </summary>
public sealed class EmployeeSessionTests
{
    [Fact]
    public void ActivityDoesNotExtendTwentyFourHourCentralVerificationBoundary()
    {
        var issued = DateTime.UtcNow;
        var session = EmployeeSession.Issue(Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(),
            issued, issued, issued.AddDays(2));
        for (var minute = 20; minute <= 23 * 60 + 40; minute += 20)
            session.RecordAuthenticatedActivity(issued.AddMinutes(minute));
        Assert.Throws<InvalidOperationException>(() => session.EnsureValidAt(issued.AddHours(24)));
    }
    [Fact]
    public void IdleTimeoutExpiresAtThirtyMinutes()
    {
        var issued = DateTime.UtcNow;
        var session = EmployeeSession.Issue(Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(),
            issued, issued, issued.AddDays(2));
        Assert.Throws<InvalidOperationException>(() => session.EnsureValidAt(issued.AddMinutes(30)));
    }
    [Fact]
    public void BranchChangeReturnsAuditFactAndUpdatesOnlyTheSessionContext()
    {
        var issued = DateTime.UtcNow;
        var session = EmployeeSession.Issue(Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(),
            issued, issued, issued.AddDays(2));
        var nextBranch = Guid.NewGuid();
        var change = session.ChangeActiveBranch(nextBranch, Guid.NewGuid(), issued.AddMinutes(1));
        Assert.Equal(nextBranch, session.ActiveBranchId);
        Assert.NotEqual(change.PreviousBranchId, change.NewBranchId);
    }
}
