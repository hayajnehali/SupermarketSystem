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
}
