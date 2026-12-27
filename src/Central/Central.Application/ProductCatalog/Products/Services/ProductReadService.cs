using Central.Application.ProductCatalog.Products.DTOs;
using Central.Application.ProductCatalog.Products.Errors;
using Central.Application.ProductCatalog.Products.Filters;
using Central.Application.ProductCatalog.Products.ReadServices;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Products.Services;

/// <summary>
/// ينسّق حالات قراءة المنتجات فقط؛ يفوّض الاستعلام إلى IProductReadService ويحوّل عدم الوجود إلى Result.
/// </summary>
public sealed class ProductReadService(IProductReadService reads)
{
    public async Task<Result<ProductResponse>> GetAsync(Guid productId, CancellationToken cancellationToken = default)
        => await reads.GetProductAsync(productId, cancellationToken) is { } product
            ? Result<ProductResponse>.Success(product)
            : Result<ProductResponse>.Failure(ProductErrors.NotFound(productId));

    public async Task<Result<ProductResponse>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return Result<ProductResponse>.Failure(Error.Validation(
                ValidationMessageKeys.Required, "The barcode is required.", nameof(barcode)));

        return await reads.GetProductByActiveBarcodeAsync(barcode.Trim(), cancellationToken) is { } product
            ? Result<ProductResponse>.Success(product)
            : Result<ProductResponse>.Failure(ProductErrors.ActiveBarcodeNotFound);
    }

    public async Task<Result<PagedResult<ProductSummaryResponse>>> SearchAsync(
        ProductFilter filter, CancellationToken cancellationToken = default)
        => Result<PagedResult<ProductSummaryResponse>>.Success(await reads.SearchAsync(filter, cancellationToken));
}
