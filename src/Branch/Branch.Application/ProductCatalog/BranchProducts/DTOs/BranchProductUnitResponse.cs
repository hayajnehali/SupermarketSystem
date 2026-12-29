using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.ProductCatalog.BranchProducts.DTOs;

/// <summary>وحدة من وحدات المنتج.</summary>
public sealed record BranchProductUnitResponse(
    Guid ProductUnitId, string Code, LocalizedString Name, bool IsInventoryBaseUnit, bool IsSellable,
    bool IsOpenPackAllowed, bool IsWeightBased, byte QuantityPrecision, bool IsActive);
