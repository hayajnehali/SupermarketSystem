using Central.Domain.Organization;
using Xunit;

namespace Central.Domain.UnitTests.Organization;

/// <summary>
/// اختبارات قواعد الفرع والموظف وتعييناته المؤرخة.
/// </summary>
public sealed class BranchAndEmployeeTests
{
    [Fact]
    public void SuspendedBranch_RejectsOperationalEdits_AndCanBeReactivated()
    {
        var branch = Branch.Create("BR01", "Amman", "Asia/Amman", Guid.NewGuid(), DateTime.UtcNow);
        branch.Suspend();
        Assert.Throws<InvalidOperationException>(() => branch.UpdateContact("New", "Asia/Amman", null, null, null));
        branch.Reactivate();
        branch.UpdateContact("New", "Asia/Amman", null, null, null);
        Assert.Equal("New", branch.Name);
    }
    [Fact]
    public void Employee_AllowsAssignmentsToMultipleBranches()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee");
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        employee.AssignToBranch(Guid.NewGuid(), start, Guid.NewGuid());
        employee.AssignToBranch(Guid.NewGuid(), start, Guid.NewGuid());
        Assert.Equal(2, employee.Assignments.Count);
    }
    [Fact]
    public void Employee_EndDateCannotPrecedeHireDate()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee", new DateOnly(2026, 2, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => employee.EndEmployment(new DateOnly(2026, 1, 31)));
    }

    [Fact]
    public void Employee_PermissionGrantAndRevocationAreSeparateAuditableHistoryRows()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee");
        var permissionId = Guid.NewGuid(); var actorId = Guid.NewGuid(); var at = DateTime.UtcNow;

        employee.RecordPermissionGrant(permissionId, EmployeePermissionGrantEffect.Grant, at, "role exception", actorId, at);
        employee.RecordPermissionGrant(permissionId, EmployeePermissionGrantEffect.Revoke, at.AddHours(1), "temporary access ended", actorId, at);

        Assert.Collection(employee.PermissionGrants,
            grant => Assert.Equal(EmployeePermissionGrantEffect.Grant, grant.Effect),
            revoke => Assert.Equal(EmployeePermissionGrantEffect.Revoke, revoke.Effect));
    }

    [Fact]
    public void RecordPermissionGrant_RequiresPermissionActorAndReason()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee");
        var at = DateTime.UtcNow; var permissionId = Guid.NewGuid(); var actorId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => employee.RecordPermissionGrant(Guid.Empty, EmployeePermissionGrantEffect.Grant, at, "reason", actorId, at));
        Assert.Throws<ArgumentException>(() => employee.RecordPermissionGrant(permissionId, EmployeePermissionGrantEffect.Grant, at, "reason", Guid.Empty, at));
        Assert.Throws<ArgumentException>(() => employee.RecordPermissionGrant(permissionId, EmployeePermissionGrantEffect.Grant, at, " ", actorId, at));
    }

    [Fact]
    public void EndPermissionGrant_ClosesHistoryWithoutRemovingIt()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee"); var at = DateTime.UtcNow;
        employee.RecordPermissionGrant(Guid.NewGuid(), EmployeePermissionGrantEffect.Grant, at, "temporary", Guid.NewGuid(), at);
        var grant = Assert.Single(employee.PermissionGrants);

        employee.EndPermissionGrant(grant.Id, at.AddHours(1));

        Assert.Contains(grant, employee.PermissionGrants);
        Assert.Equal(at.AddHours(1), grant.EffectiveToUtc);
        Assert.Throws<InvalidOperationException>(() => employee.EndPermissionGrant(grant.Id, at.AddHours(2)));
    }

    [Fact]
    public void EndedEmployee_CannotChangePermissionGrantHistory()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-1", "Employee"); var at = DateTime.UtcNow;
        employee.EndEmployment(DateOnly.FromDateTime(at));

        Assert.Throws<InvalidOperationException>(() => employee.RecordPermissionGrant(Guid.NewGuid(), EmployeePermissionGrantEffect.Grant,
            at, "reason", Guid.NewGuid(), at));
    }
}
