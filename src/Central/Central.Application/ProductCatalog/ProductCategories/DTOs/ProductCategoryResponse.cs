using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.ProductCategories.DTOs;

/// <summary>بيانات تصنيف المنتجات المعروضة خارج طبقة Application.</summary>
public sealed record ProductCategoryResponse(
    Guid Id,
    Guid? ParentCategoryId,
    string CategoryCode,
    LocalizedString Name,
    LocalizedString? Description,
    int DisplayOrder,
    bool IsActive);
