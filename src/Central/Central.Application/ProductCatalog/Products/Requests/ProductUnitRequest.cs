using Central.Domain.ProductCatalog.Products;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>A product unit, given either while creating the product or when adding a unit to it.</summary>
public sealed record ProductUnitRequest(
    string Code,
    LocalizedString Name,
    ProductUnitKind Kind,
    bool IsInventoryBaseUnit,
    bool IsSellable,
    bool IsOpenPackAllowed,
    bool IsWeightBased,
    byte QuantityPrecision);
