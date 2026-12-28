using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>The supplier's own code or barcode for a product.</summary>
public sealed record SupplierProductIdentifierResponse(
    Guid Id,
    Guid SupplierId,
    string SupplierCode,
    Guid ProductId,
    string Sku,
    LocalizedString ProductName,
    Guid? ProductUnitId,
    string? SupplierProductCode,
    string? SupplierBarcode,
    bool IsActive);
