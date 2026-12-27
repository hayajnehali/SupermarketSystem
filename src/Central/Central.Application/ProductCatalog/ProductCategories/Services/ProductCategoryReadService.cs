using Central.Application.ProductCatalog.ProductCategories.DTOs;
using Central.Application.ProductCatalog.ProductCategories.Errors;
using Central.Application.ProductCatalog.ProductCategories.Filters;
using Central.Application.ProductCatalog.ProductCategories.ReadServices;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.ProductCategories.Services;

/// <summary>
/// ينسّق حالات قراءة تصنيفات المنتجات فقط؛ يفوّض الاستعلام إلى IProductCategoryReadService ويحوّل عدم الوجود إلى Result.
/// </summary>
public sealed class ProductCategoryReadService(IProductCategoryReadService reads)
{
    public async Task<Result<ProductCategoryResponse>> GetAsync(Guid categoryId, CancellationToken cancellationToken = default)
        => await reads.GetCategoryAsync(categoryId, cancellationToken) is { } category
            ? Result<ProductCategoryResponse>.Success(category)
            : Result<ProductCategoryResponse>.Failure(ProductCategoryErrors.NotFound(categoryId));

    public async Task<Result<PagedResult<ProductCategoryResponse>>> SearchAsync(
        CategoryFilter filter, CancellationToken cancellationToken = default)
        => Result<PagedResult<ProductCategoryResponse>>.Success(await reads.SearchAsync(filter, cancellationToken));
}
