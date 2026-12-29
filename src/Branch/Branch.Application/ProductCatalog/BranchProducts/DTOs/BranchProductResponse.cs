using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.ProductCatalog.BranchProducts.DTOs;

/// <summary>منتج كامل كما وصل من المركز.</summary>
public sealed record BranchProductResponse(
    Guid ProductId,
    string Sku,
    LocalizedString Name,
    bool RequiresExpiryTracking,
    bool IsActive,
    IReadOnlyList<BranchProductUnitResponse> Units,
    IReadOnlyList<BranchProductBarcodeResponse> Barcodes,
    IReadOnlyList<BranchProductUnitConversionResponse> UnitConversions);
