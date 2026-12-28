namespace Central.Application.ProductCatalog.ProductCategories.Models;

/// <summary>What the database knows about a new category; without a parent, the parent counts as available.</summary>
public sealed record NewProductCategoryChecks(bool CodeExists, bool ParentIsAvailable);
