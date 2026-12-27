using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Brands.Filters;

/// <summary>Search criteria for brands; the text matches the code or either localized name.</summary>
public sealed class BrandFilter : BaseFilter
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}
