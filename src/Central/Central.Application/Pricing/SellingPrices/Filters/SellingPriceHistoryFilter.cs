using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Pricing.SellingPrices.Filters;

/// <summary>Search criteria for the published prices, past and future ones included.</summary>
public sealed class SellingPriceHistoryFilter : BaseFilter
{
    public Guid? ProductId { get; init; }
    public Guid? ProductUnitId { get; init; }
}
