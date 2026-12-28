using Central.Application.ProductCatalog.Products.DTOs;
using Central.Application.ProductCatalog.Products.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Products.ReadServices;

/// <summary>
/// Read-only product queries that project straight to response models without loading the aggregate.
/// </summary>
public interface IProductReadService
{
    Task<Result<PagedResult<ProductSummaryResponse>>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken);
    Task<Result<ProductResponse>> GetAsync(Guid productId, CancellationToken cancellationToken);
    Task<Result<ProductResponse>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken);
}
