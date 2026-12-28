using Central.Application.ProductCatalog.ProductCategories.DTOs;
using Central.Application.ProductCatalog.ProductCategories.Errors;
using Central.Application.ProductCatalog.ProductCategories.Filters;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;
using System.Linq.Expressions;

namespace Central.Infrastructure.ProductCatalog.ProductCategories.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة تصنيفات المنتجات بإسقاط مباشر إلى نماذج الاستجابة، دون تحميل Aggregate ودون تتبّع.
/// </summary>
public sealed class ProductCategoryReadService(IBaseRepository<ProductCategory> categories) : IProductCategoryReadService
{
    private static readonly Expression<Func<ProductCategory, ProductCategoryResponse>> ToCategory = x =>
        new ProductCategoryResponse(x.Id, x.ParentCategoryId, x.CategoryCode, x.Name, x.Description, x.DisplayOrder, x.IsActive);

    public async Task<Result<PagedResult<ProductCategoryResponse>>> SearchAsync(CategoryFilter filter, CancellationToken cancellationToken)
    {
        var query = categories.Query().AsNoTracking();
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.CategoryCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.CategoryCode)
            .Select(ToCategory)
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<ProductCategoryResponse>>.Success(page);
    }

    public async Task<Result<ProductCategoryResponse>> GetAsync(Guid categoryId, CancellationToken cancellationToken)
        => await categories.Query().AsNoTracking().Where(x => x.Id == categoryId).Select(ToCategory)
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<ProductCategoryResponse>.Success(found)
            : Result<ProductCategoryResponse>.Failure(ProductCategoryErrors.NotFound(categoryId));
}
