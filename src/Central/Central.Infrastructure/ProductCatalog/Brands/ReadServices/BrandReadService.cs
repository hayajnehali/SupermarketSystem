using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Filters;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Central.Domain.ProductCatalog.Brands;
using Central.Infrastructure.Persistence.Repositories;
using Central.Infrastructure.ProductCatalog.ReadServices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Infrastructure.Shared.Persistence;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.Brands.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة العلامات التجارية بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class BrandReadService(IBaseRepository<Brand> brands) : IBrandReadService
{
    private static readonly Expression<Func<Brand, BrandResponse>> ToBrand = x =>
        new BrandResponse(x.Id, x.BrandCode, x.Name, x.Description, x.IsActive);

    public Task<PagedResult<BrandResponse>> SearchAsync(BrandFilter filter, CancellationToken cancellationToken)
    {
        var query = brands.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.BrandCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        return query.OrderBy(x => x.BrandCode).Select(ToBrand).ToPagedResultAsync(filter, cancellationToken);
    }

    public Task<BrandResponse?> GetBrandAsync(Guid brandId, CancellationToken cancellationToken)
        => brands.Query().AsNoTracking().Where(x => x.Id == brandId).Select(ToBrand)
            .FirstOrDefaultAsync(cancellationToken);
}
