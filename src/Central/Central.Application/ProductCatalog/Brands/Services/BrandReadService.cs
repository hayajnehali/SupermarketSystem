using Central.Application.ProductCatalog.Brands.DTOs;
using Central.Application.ProductCatalog.Brands.Errors;
using Central.Application.ProductCatalog.Brands.Filters;
using Central.Application.ProductCatalog.Brands.ReadServices;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Brands.Services;

/// <summary>
/// ينسّق حالات قراءة العلامات التجارية فقط؛ يفوّض الاستعلام إلى IBrandReadService ويحوّل عدم الوجود إلى Result.
/// </summary>
public sealed class BrandReadService(IBrandReadService reads)
{
    public async Task<Result<BrandResponse>> GetAsync(Guid brandId, CancellationToken cancellationToken = default)
        => await reads.GetBrandAsync(brandId, cancellationToken) is { } brand
            ? Result<BrandResponse>.Success(brand)
            : Result<BrandResponse>.Failure(BrandErrors.NotFound(brandId));

    public async Task<Result<PagedResult<BrandResponse>>> SearchAsync(
        BrandFilter filter, CancellationToken cancellationToken = default)
        => Result<PagedResult<BrandResponse>>.Success(await reads.SearchAsync(filter, cancellationToken));
}
