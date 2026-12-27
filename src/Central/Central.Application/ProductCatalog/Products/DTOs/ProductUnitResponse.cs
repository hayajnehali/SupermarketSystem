using Central.Domain.ProductCatalog.Products;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>وحدة قياس أو بيع تابعة للمنتج.</summary>
public sealed record ProductUnitResponse(
    Guid Id,
    string Code,
    LocalizedString Name,
    ProductUnitKind Kind,
    bool IsInventoryBaseUnit,
    bool IsSellable,
    bool IsOpenPackAllowed,
    bool IsWeightBased,
    byte QuantityPrecision,
    bool IsActive);
