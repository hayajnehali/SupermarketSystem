using Central.Application.ProductCatalog.Products.DTOs;
using Central.Application.ProductCatalog.Products.Filters;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Products.ReadServices;

/// <summary>
/// Read-only product queries that project straight to response models without loading the aggregate.
/// </summary>
public interface IProductReadService
{
    Task<PagedResult<ProductSummaryResponse>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken);
    Task<ProductResponse?> GetProductAsync(Guid productId, CancellationToken cancellationToken);
    Task<ProductResponse?> GetProductByActiveBarcodeAsync(string barcode, CancellationToken cancellationToken);
}
