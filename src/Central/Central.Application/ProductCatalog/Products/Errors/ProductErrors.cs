using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Products.Errors;

/// <summary>
/// أخطاء حالات استخدام المنتج وما يتبعه.
/// </summary>
internal static class ProductErrors
{
    public const string RuleViolation = "Product.RuleViolation";

    public static readonly Error ActiveBarcodeNotFound
        = Error.NotFound("Product.ActiveBarcodeNotFound", "No product has this active barcode.");

    public static readonly Error ComponentNotAvailable
        = Error.Conflict("Product.ComponentNotAvailable",
            "The component must be an active product with the given active unit.");

    public static Error NotFound(Guid productId)
        => Error.NotFound("Product.NotFound", $"Product '{productId}' does not exist.");

    public static Error CategoryNotAvailable(Guid categoryId)
        => Error.Conflict("Product.CategoryNotAvailable", $"Active category '{categoryId}' does not exist.");

    public static Error BrandNotAvailable(Guid brandId)
        => Error.Conflict("Product.BrandNotAvailable", $"Brand '{brandId}' does not exist or is inactive.");

    public static Error CountryNotAvailable(Guid countryId)
        => Error.Conflict("Product.CountryNotAvailable", $"Country '{countryId}' does not exist or is inactive.");

    public static Error SkuInUse(string sku)
        => Error.Conflict("Product.SkuInUse", $"SKU '{sku}' is already in use.", sku);

    public static Error BarcodeInUse(string ownerSku)
        => Error.Conflict("Product.BarcodeInUse", $"The barcode is already active on product '{ownerSku}'.", ownerSku);
}
