using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.ProductCatalog.BranchProducts.DTOs;

/// <summary>منتج في قائمة البحث.</summary>
public sealed record BranchProductSummaryResponse(
    Guid ProductId, string Sku, LocalizedString Name, bool RequiresExpiryTracking, bool IsActive);
