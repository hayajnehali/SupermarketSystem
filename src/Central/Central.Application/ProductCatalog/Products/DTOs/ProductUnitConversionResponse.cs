namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>تحويل مؤرخ بين وحدتين للمنتج.</summary>
public sealed record ProductUnitConversionResponse(
    Guid Id,
    Guid FromProductUnitId,
    Guid ToProductUnitId,
    decimal ConversionFactor,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    bool IsActive);
