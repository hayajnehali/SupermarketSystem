namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Input for a dated conversion between two units of the same product.</summary>
public sealed record ProductUnitConversionRequest(
    Guid FromProductUnitId,
    Guid ToProductUnitId,
    decimal ConversionFactor,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc = null);
