using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.BranchConnections.Filters;

/// <summary>Search criteria for branch connections; the text matches the branch code or either name.</summary>
public sealed class BranchConnectionFilter : BaseFilter
{
    public string? Search { get; init; }
}
