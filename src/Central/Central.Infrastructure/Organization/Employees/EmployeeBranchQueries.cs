using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;

namespace Central.Infrastructure.Organization.Employees;

/// <summary>
/// التعريف الوحيد للفروع التي يستطيع الموظف العمل فيها الآن: موظف فعّال وفرع فعّال وتعيين سارٍ.
/// </summary>
internal static class EmployeeBranchQueries
{
    /// <param name="branches">Every branch.</param>
    /// <param name="employee">The query that selects the one employee.</param>
    /// <param name="atUtc">The moment at which the assignment must apply.</param>
    public static IQueryable<Branch> AvailableTo(
        this IQueryable<Branch> branches, IQueryable<Employee> employee, DateTime atUtc)
    {
        var assigned = employee
            .Where(x => x.Status == EmployeeStatus.Active)
            .SelectMany(x => x.Assignments)
            .Where(x => x.EffectiveFromUtc <= atUtc && (x.EffectiveToUtc == null || x.EffectiveToUtc > atUtc))
            .Select(x => x.BranchId);
        return branches.Where(x => x.Status == BranchStatus.Active && assigned.Contains(x.Id));
    }
}
