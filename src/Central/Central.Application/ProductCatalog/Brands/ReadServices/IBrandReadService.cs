using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Filters;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Brands.ReadServices;

/// <summary>
/// Read-only brand queries that project straight to response models without loading the aggregate.
/// </summary>
public interface IBrandReadService
{
    Task<PagedResult<BrandResponse>> SearchAsync(BrandFilter filter, CancellationToken cancellationToken);
    Task<BrandResponse?> GetBrandAsync(Guid brandId, CancellationToken cancellationToken);
}
