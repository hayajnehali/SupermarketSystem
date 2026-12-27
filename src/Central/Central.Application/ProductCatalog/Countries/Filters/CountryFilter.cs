using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Countries.Filters;

/// <summary>Search criteria for countries; the text matches the code or either localized name.</summary>
public sealed class CountryFilter : BaseFilter
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}
