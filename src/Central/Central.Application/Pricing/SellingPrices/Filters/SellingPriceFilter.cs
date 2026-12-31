using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Pricing.SellingPrices.Filters;

/// <summary>Search criteria for the units on sale; the text matches the SKU and both names.</summary>
public sealed class SellingPriceFilter : BaseFilter
{
    public string? Search { get; init; }

    /// <summary>False finds the units that cannot be sold yet, because no price applies to them now.</summary>
    public bool? HasPrice { get; init; }
}
