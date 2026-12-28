using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.Permissions.Filters;

/// <summary>Search criteria for permissions.</summary>
public sealed class PermissionFilter : BaseFilter
{
    public string? ModuleCode { get; init; }
    public bool? IsActive { get; init; }
}
