using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Brands.ReadServices;

/// <summary>
/// Read-only brand queries that project straight to response models without loading the aggregate.
/// </summary>
public interface IBrandReadService
{
    Task<Result<PagedResult<BrandResponse>>> SearchAsync(BrandFilter filter, CancellationToken cancellationToken);
    Task<Result<BrandResponse>> GetAsync(Guid brandId, CancellationToken cancellationToken);
}
