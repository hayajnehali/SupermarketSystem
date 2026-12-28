using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>A dated purchase price with its supplier, product and unit.</summary>
public sealed record SupplierProductPriceResponse(
    Guid Id,
    Guid SupplierId,
    string SupplierCode,
    string SupplierName,
    Guid ProductId,
    string Sku,
    LocalizedString ProductName,
    Guid ProductUnitId,
    string UnitCode,
    string CurrencyCode,
    decimal UnitPurchasePrice,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    bool IsActive);
