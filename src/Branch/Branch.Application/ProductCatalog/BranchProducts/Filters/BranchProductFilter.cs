using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.ProductCatalog.BranchProducts.Filters;

/// <summary>Search criteria for the products of the branch; the text matches the SKU and both names.</summary>
public sealed class BranchProductFilter : BaseFilter
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}
