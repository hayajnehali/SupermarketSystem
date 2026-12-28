using Central.Application.ProductCatalog.ProductCategories.DTOs;
using Central.Application.ProductCatalog.ProductCategories.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.ProductCategories.ReadServices;

/// <summary>
/// Read-only product category queries that project straight to response models without loading the aggregate.
/// </summary>
public interface IProductCategoryReadService
{
    Task<Result<PagedResult<ProductCategoryResponse>>> SearchAsync(CategoryFilter filter, CancellationToken cancellationToken);
    Task<Result<ProductCategoryResponse>> GetAsync(Guid categoryId, CancellationToken cancellationToken);
}
