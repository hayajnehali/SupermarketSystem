using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.ProductCategories.Requests;

/// <summary>Input DTO for creating a product category; localized text requires Arabic and English values.</summary>
public sealed record CreateProductCategoryRequest(
    Guid? ParentCategoryId,
    string CategoryCode,
    LocalizedString Name,
    LocalizedString? Description = null,
    int DisplayOrder = 0);