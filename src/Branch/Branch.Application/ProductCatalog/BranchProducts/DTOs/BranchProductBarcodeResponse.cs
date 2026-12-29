namespace Branch.Application.ProductCatalog.BranchProducts.DTOs;

/// <summary>باركود للمنتج، أو لوحدة منه عندما تُذكر الوحدة.</summary>
public sealed record BranchProductBarcodeResponse(string Value, Guid? ProductUnitId, bool IsActive);
