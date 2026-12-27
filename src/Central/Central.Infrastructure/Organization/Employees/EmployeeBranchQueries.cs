using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;

namespace Central.Infrastructure.Organization.Employees;

/// <summary>
/// التعريف الوحيد للفروع التي يستطيع الموظف العمل فيها الآن: موظف فعّال وفرع فعّال وتعيين سارٍ.
/// </summary>
internal static class EmployeeBranchQueries
{
    public static IQueryable<Branch> AvailableTo(
        this IQueryable<Branch> branches, IQueryable<Employee> employees, Guid employeeId, DateTime atUtc)
    {
        var assigned = employees
            .Where(x => x.Id == employeeId && x.Status == EmployeeStatus.Active)
            .SelectMany(x => x.Assignments)
            .Where(x => x.EffectiveFromUtc <= atUtc && (x.EffectiveToUtc == null || x.EffectiveToUtc > atUtc))
            .Select(x => x.BranchId);
        return branches.Where(x => x.Status == BranchStatus.Active && assigned.Contains(x.Id));
    }
}
