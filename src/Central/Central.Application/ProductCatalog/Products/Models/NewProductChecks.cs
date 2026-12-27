namespace Central.Application.ProductCatalog.Products.Models;

/// <summary>
/// Results of the checks that precede creating a product in an active category.
/// Brand and country are optional, so each one is available when the product does not name it.
/// </summary>
public sealed record NewProductChecks(bool BrandIsAvailable, bool CountryIsAvailable, bool SkuExists);
