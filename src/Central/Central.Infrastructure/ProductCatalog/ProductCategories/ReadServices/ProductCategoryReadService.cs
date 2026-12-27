using Central.Application.ProductCatalog.ProductCategories.DTOs;
using Central.Application.ProductCatalog.ProductCategories.Filters;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Infrastructure.Persistence.Repositories;
using Central.Infrastructure.ProductCatalog.ReadServices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.Infrastructure.Shared.Persistence;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.ProductCategories.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة تصنيفات المنتجات بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class ProductCategoryReadService(IBaseRepository<ProductCategory> categories) : IProductCategoryReadService
{
    private static readonly Expression<Func<ProductCategory, ProductCategoryResponse>> ToCategory = x =>
        new ProductCategoryResponse(x.Id, x.ParentCategoryId, x.CategoryCode, x.Name, x.Description, x.DisplayOrder, x.IsActive);

    public Task<PagedResult<ProductCategoryResponse>> SearchAsync(CategoryFilter filter, CancellationToken cancellationToken)
    {
        var query = categories.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.CategoryCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        return query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.CategoryCode)
            .Select(ToCategory)
            .ToPagedResultAsync(filter, cancellationToken);
    }

    public Task<ProductCategoryResponse?> GetCategoryAsync(Guid categoryId, CancellationToken cancellationToken)
        => categories.Query().AsNoTracking().Where(x => x.Id == categoryId).Select(ToCategory)
            .FirstOrDefaultAsync(cancellationToken);
}
