using Branch.Application.ProductCatalog.BranchProducts.DTOs;
using Branch.Application.ProductCatalog.BranchProducts.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.ProductCatalog.BranchProducts.ReadServices;

/// <summary>Read-only product queries on the data that arrived from Central; they work without internet.</summary>
public interface IBranchProductReadService
{
    Task<Result<PagedResult<BranchProductSummaryResponse>>> SearchAsync(BranchProductFilter filter, CancellationToken cancellationToken);
    Task<Result<BranchProductResponse>> GetAsync(Guid productId, CancellationToken cancellationToken);
    Task<Result<BranchProductResponse>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken);
}
