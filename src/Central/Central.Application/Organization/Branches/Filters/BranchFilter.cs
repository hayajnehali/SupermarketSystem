using Central.Domain.Organization.Branches;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Organization.Branches.Filters;

/// <summary>Search criteria for branches; the text matches the code or either localized name.</summary>
public sealed class BranchFilter : BaseFilter
{
    public string? Search { get; init; }
    public BranchStatus? Status { get; init; }
}
