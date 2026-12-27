using Central.Domain.ProductCatalog.Products;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>تفاصيل المنتج مع وحداته وباركوداته وتحويلاته ومكوناته.</summary>
public sealed record ProductResponse(
    Guid Id,
    string Sku,
    LocalizedString Name,
    LocalizedString? Description,
    Guid CategoryId,
    Guid? BrandId,
    Guid? CountryOfOriginId,
    bool RequiresExpiryTracking,
    ProductStatus Status,
    IReadOnlyList<ProductUnitResponse> Units,
    IReadOnlyList<ProductBarcodeResponse> Barcodes,
    IReadOnlyList<ProductUnitConversionResponse> UnitConversions,
    IReadOnlyList<ProductComponentResponse> Components);
