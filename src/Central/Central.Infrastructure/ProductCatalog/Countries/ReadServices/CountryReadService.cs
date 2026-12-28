using Central.Application.ProductCatalog.Countries.DTOs;
using Central.Application.ProductCatalog.Countries.Errors;
using Central.Application.ProductCatalog.Countries.Filters;
using Central.Application.ProductCatalog.Countries.ReadServices;
using Central.Domain.ProductCatalog.Countries;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.Countries.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة الدول بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class CountryReadService(IBaseRepository<Country> countries) : ICountryReadService
{
    private static readonly Expression<Func<Country, CountryResponse>> ToCountry = x =>
        new CountryResponse(x.Id, x.CountryCode, x.Name, x.IsActive);

    public async Task<Result<PagedResult<CountryResponse>>> SearchAsync(CountryFilter filter, CancellationToken cancellationToken)
    {
        var query = countries.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.CountryCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.CountryCode).Select(ToCountry).ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<CountryResponse>>.Success(page);
    }

    public async Task<Result<CountryResponse>> GetAsync(Guid countryId, CancellationToken cancellationToken)
        => await countries.Query().AsNoTracking().Where(x => x.Id == countryId).Select(ToCountry)
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<CountryResponse>.Success(found)
            : Result<CountryResponse>.Failure(CountryErrors.NotFound(countryId));
}
