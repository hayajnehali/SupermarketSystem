using Central.Domain.ProductCatalog.Products;

namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>باركود مرتبط بالمنتج.</summary>
public sealed record ProductBarcodeResponse(
    Guid Id,
    string Value,
    ProductBarcodeType Type,
    Guid? ProductUnitId,
    bool IsPrimary,
    bool IsActive);
