using Central.Application.Pricing.SellingPrices.DTOs;
using Central.Application.Pricing.SellingPrices.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Pricing.SellingPrices.ReadServices;

/// <summary>Read-only queries on the prices that apply now and on all published prices.</summary>
public interface ISellingPriceReadService
{
    Task<Result<PagedResult<SellingPriceResponse>>> SearchAsync(SellingPriceFilter filter, CancellationToken cancellationToken);
    Task<Result<PagedResult<SellingPriceHistoryResponse>>> SearchHistoryAsync(
        SellingPriceHistoryFilter filter, CancellationToken cancellationToken);
}
