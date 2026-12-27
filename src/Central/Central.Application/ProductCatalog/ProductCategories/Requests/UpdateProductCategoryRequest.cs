using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.ProductCategories.Requests;

/// <summary>Replaces the descriptive fields and display order of a category.</summary>
public sealed record UpdateProductCategoryRequest(LocalizedString Name, LocalizedString? Description, int DisplayOrder);
