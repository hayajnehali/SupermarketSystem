using Central.Application.ProductCatalog.Countries.DTOs;
using Central.Application.ProductCatalog.Countries.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Countries.ReadServices;

/// <summary>
/// Read-only country queries that project straight to response models without loading the aggregate.
/// </summary>
public interface ICountryReadService
{
    Task<Result<PagedResult<CountryResponse>>> SearchAsync(CountryFilter filter, CancellationToken cancellationToken);
    Task<Result<CountryResponse>> GetAsync(Guid countryId, CancellationToken cancellationToken);
}
