using Central.Application.ProductCatalog.Countries.DTOs;
using Central.Application.ProductCatalog.Countries.Filters;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Countries.ReadServices;

/// <summary>
/// Read-only country queries that project straight to response models without loading the aggregate.
/// </summary>
public interface ICountryReadService
{
    Task<PagedResult<CountryResponse>> SearchAsync(CountryFilter filter, CancellationToken cancellationToken);
    Task<CountryResponse?> GetCountryAsync(Guid countryId, CancellationToken cancellationToken);
}
