using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Requests;

/// <summary>Input model for creating a product; localized text requires Arabic and English values.</summary>
public sealed record CreateProductRequest(
    string Sku,
    LocalizedString Name,
    Guid CategoryId,
    Guid? BrandId,
    Guid? CountryOfOriginId,
    bool RequiresExpiryTracking,
    bool Activate,
    IReadOnlyCollection<CreateProductUnitInput> Units,
    LocalizedString? Description = null);

public sealed record CreateProductUnitInput(
    string Code,
    LocalizedString Name,
    Central.Domain.ProductCatalog.ProductUnitKind Kind,
    bool IsInventoryBaseUnit,
    bool IsSellable,
    bool IsOpenPackAllowed,
    bool IsWeightBased,
    byte QuantityPrecision);