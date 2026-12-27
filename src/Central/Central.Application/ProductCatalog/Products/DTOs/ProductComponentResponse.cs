namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>مكوّن مؤرخ في منتج مركب.</summary>
public sealed record ProductComponentResponse(
    Guid Id,
    Guid ComponentProductId,
    Guid ComponentProductUnitId,
    decimal ComponentQuantity,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    bool IsActive);
