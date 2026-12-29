namespace Branch.Application.ProductCatalog.BranchProducts.DTOs;

/// <summary>كم وحدة هدف تحتوي وحدة المصدر، خلال فترة.</summary>
public sealed record BranchProductUnitConversionResponse(
    Guid FromProductUnitId, Guid ToProductUnitId, decimal ConversionFactor, DateTime EffectiveFromUtc, DateTime? EffectiveToUtc);
