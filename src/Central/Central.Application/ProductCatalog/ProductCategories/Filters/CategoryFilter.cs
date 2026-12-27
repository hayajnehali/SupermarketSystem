using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.ProductCategories.Filters;

/// <summary>Search criteria for categories; the text matches the code or either localized name.</summary>
public sealed class CategoryFilter : BaseFilter
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}
