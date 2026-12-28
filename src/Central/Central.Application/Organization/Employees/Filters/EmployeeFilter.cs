using Central.Domain.Organization.Employees;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.Employees.Filters;

/// <summary>
/// Search criteria for employees; the text matches the number, name or user name, and the branch matches
/// current assignments.
/// </summary>
public sealed class EmployeeFilter : BaseFilter
{
    public string? Search { get; init; }
    public EmployeeStatus? Status { get; init; }
    public Guid? BranchId { get; init; }
    public Guid? RoleId { get; init; }
}
