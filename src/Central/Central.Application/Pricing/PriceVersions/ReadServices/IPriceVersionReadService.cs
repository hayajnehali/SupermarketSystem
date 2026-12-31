using Central.Application.Pricing.PriceVersions.DTOs;
using Central.Application.Pricing.PriceVersions.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Pricing.PriceVersions.ReadServices;

/// <summary>Read-only price list queries that project straight to response models.</summary>
public interface IPriceVersionReadService
{
    Task<Result<PagedResult<PriceVersionSummaryResponse>>> SearchAsync(PriceVersionFilter filter, CancellationToken cancellationToken);
    Task<Result<PriceVersionResponse>> GetAsync(Guid priceVersionId, CancellationToken cancellationToken);
}
