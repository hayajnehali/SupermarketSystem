using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Central.Application.ProductCatalog.Products.ReadServices;

/// <summary>The products that changed since a branch last asked. Drafts are left out.</summary>
public interface IProductChangeReadService
{
    Task<Result<ChangesResponse<ProductContent>>> GetChangedProductsAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken);
}
