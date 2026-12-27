using Central.Domain.ProductCatalog.Products;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.DTOs;

/// <summary>ملخص المنتج في قوائم البحث.</summary>
public sealed record ProductSummaryResponse(
    Guid Id,
    string Sku,
    LocalizedString Name,
    Guid CategoryId,
    Guid? BrandId,
    ProductStatus Status);
