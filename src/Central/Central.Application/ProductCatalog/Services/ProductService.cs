using Central.Application.Abstractions;
using Central.Application.ProductCatalog.Interfaces;
using Central.Application.ProductCatalog.Requests;
using Central.Domain.ProductCatalog;

namespace Central.Application.ProductCatalog.Services;

/// <summary>
/// Application service for Product Catalog use cases.
/// It coordinates repositories and commits once at the use-case boundary.
/// Domain invariants remain inside Product and its child entities.
/// </summary>
public sealed class ProductService(
    IProductRepository products,
    IProductCategoryRepository categories,
    IBrandRepository brands,
    ICountryRepository countries,
    ICentralUnitOfWork unitOfWork)
{
    public async Task<Guid> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Units);

        if (!await categories.IsActiveByIdAsync(request.CategoryId, cancellationToken))
            throw new InvalidOperationException($"Active category '{request.CategoryId}' does not exist.");

        if (request.BrandId is { } brandId
            && !await brands.IsActiveByIdAsync(brandId, cancellationToken))
        {
            throw new InvalidOperationException($"Brand '{brandId}' does not exist or is inactive.");
        }

        if (request.CountryOfOriginId is { } countryId
            && !await countries.IsActiveByIdAsync(countryId, cancellationToken))
        {
            throw new InvalidOperationException($"Country '{countryId}' does not exist or is inactive.");
        }

        var product = Product.Create(
            request.Sku,
            request.Name,
            request.CategoryId,
            request.BrandId,
            request.CountryOfOriginId,
            request.RequiresExpiryTracking,
            request.Description);

        foreach (var unit in request.Units)
        {
            product.AddUnit(
                unit.Code,
                unit.Name,
                unit.Kind,
                unit.IsInventoryBaseUnit,
                unit.IsSellable,
                unit.IsOpenPackAllowed,
                unit.IsWeightBased,
                unit.QuantityPrecision);
        }

        if (request.Activate)
            product.Activate();

        if (await products.ExistsBySkuAsync(product.Sku, cancellationToken))
            throw new InvalidOperationException($"SKU '{product.Sku}' is already in use.");

        products.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}
