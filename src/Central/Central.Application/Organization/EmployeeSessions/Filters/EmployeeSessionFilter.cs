using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.EmployeeSessions.Filters;

/// <summary>Search criteria for sessions; open means neither revoked, expired nor idle for too long.</summary>
public sealed class EmployeeSessionFilter : BaseFilter
{
    public Guid? EmployeeId { get; init; }
    public bool? IsOpen { get; init; }
}
