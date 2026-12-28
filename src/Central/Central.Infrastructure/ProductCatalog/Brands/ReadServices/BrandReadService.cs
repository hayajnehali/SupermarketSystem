using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Errors;
using Central.Application.ProductCatalog.Brands.Filters;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Central.Domain.ProductCatalog.Brands;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.Brands.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة العلامات التجارية بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class BrandReadService(IBaseRepository<Brand> brands) : IBrandReadService
{
    private static readonly Expression<Func<Brand, BrandResponse>> ToBrand = x =>
        new BrandResponse(x.Id, x.BrandCode, x.Name, x.Description, x.IsActive);

    public async Task<Result<PagedResult<BrandResponse>>> SearchAsync(BrandFilter filter, CancellationToken cancellationToken)
    {
        var query = brands.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.BrandCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.BrandCode).Select(ToBrand).ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BrandResponse>>.Success(page);
    }

    public async Task<Result<BrandResponse>> GetAsync(Guid brandId, CancellationToken cancellationToken)
        => await brands.Query().AsNoTracking().Where(x => x.Id == brandId).Select(ToBrand)
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BrandResponse>.Success(found)
            : Result<BrandResponse>.Failure(BrandErrors.NotFound(brandId));
}
