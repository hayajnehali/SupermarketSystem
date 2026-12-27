using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Input model for creating a product; localized text requires Arabic and English values.</summary>
public sealed record CreateProductRequest(
    string Sku,
    LocalizedString Name,
    Guid CategoryId,
    Guid? BrandId,
    Guid? CountryOfOriginId,
    bool RequiresExpiryTracking,
    bool Activate,
    IReadOnlyCollection<ProductUnitRequest> Units,
    LocalizedString? Description = null);
