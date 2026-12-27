using Central.Application.ProductCatalog.Countries.DTOs;
using Central.Application.ProductCatalog.Countries.Errors;
using Central.Application.ProductCatalog.Countries.Filters;
using Central.Application.ProductCatalog.Countries.ReadServices;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Countries.Services;

/// <summary>
/// ينسّق حالات قراءة الدول فقط؛ يفوّض الاستعلام إلى ICountryReadService ويحوّل عدم الوجود إلى Result.
/// </summary>
public sealed class CountryReadService(ICountryReadService reads)
{
    public async Task<Result<CountryResponse>> GetAsync(Guid countryId, CancellationToken cancellationToken = default)
        => await reads.GetCountryAsync(countryId, cancellationToken) is { } country
            ? Result<CountryResponse>.Success(country)
            : Result<CountryResponse>.Failure(CountryErrors.NotFound(countryId));

    public async Task<Result<PagedResult<CountryResponse>>> SearchAsync(
        CountryFilter filter, CancellationToken cancellationToken = default)
        => Result<PagedResult<CountryResponse>>.Success(await reads.SearchAsync(filter, cancellationToken));
}
