using Central.Domain.Pricing.PriceVersions;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Pricing.PriceVersions.Filters;

/// <summary>Search criteria for price lists; the product finds every list that has a price for it.</summary>
public sealed class PriceVersionFilter : BaseFilter
{
    public PriceVersionStatus? Status { get; init; }
    public Guid? ProductId { get; init; }
}
