using Central.Application.ProductCatalog.Products.Models;
using Central.Domain.ProductCatalog.Products;

namespace Central.Application.ProductCatalog.Products.Repositories;

/// <summary>
/// Persistence contract for the Product aggregate root.
/// Child entities are owned by Product and therefore have no separate repository.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Loads the tracked product with the given parts in one query. A part that is not loaded looks empty to Domain,
    /// so the caller names every part that the rule needs.
    /// </summary>
    Task<Product?> GetByIdAsync(Guid productId, ProductParts parts, CancellationToken cancellationToken);

    /// <summary>Returns the SKU of the product that owns an active barcode, or null when the barcode is free.</summary>
    Task<string?> FindSkuByActiveBarcodeAsync(string barcode, CancellationToken cancellationToken);

    /// <summary>Tells whether the product is active and owns the given active unit.</summary>
    Task<bool> IsActiveWithUnitAsync(Guid productId, Guid productUnitId, CancellationToken cancellationToken);

    /// <summary>Tells whether the product exists and, when a unit is given, owns it.</summary>
    Task<bool> ExistsWithUnitAsync(Guid productId, Guid? productUnitId, CancellationToken cancellationToken);

    /// <summary>
    /// Checks everything a new product refers to in one query; null means the category is missing or inactive.
    /// </summary>
    Task<NewProductChecks?> CheckNewProductAsync(
        string sku, Guid categoryId, Guid? brandId, Guid? countryId, CancellationToken cancellationToken);

    void Add(Product product);
}
