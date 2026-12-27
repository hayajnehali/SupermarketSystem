using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Brands.DTOs;

/// <summary>بيانات العلامة التجارية المعروضة خارج طبقة Application.</summary>
public sealed record BrandResponse(Guid Id, string BrandCode, LocalizedString Name, LocalizedString? Description, bool IsActive);
