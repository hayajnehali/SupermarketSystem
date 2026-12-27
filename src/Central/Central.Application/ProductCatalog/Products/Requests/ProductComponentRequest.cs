namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Input for a dated component of a composite product.</summary>
public sealed record ProductComponentRequest(
    Guid ComponentProductId,
    Guid ComponentProductUnitId,
    decimal ComponentQuantity,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc = null);
