using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.ProductCategories.Errors;

/// <summary>
/// أخطاء حالات استخدام تصنيفات المنتجات.
/// </summary>
internal static class ProductCategoryErrors
{
    public const string RuleViolation = "ProductCategory.RuleViolation";

    public static Error NotFound(Guid categoryId)
        => Error.NotFound("ProductCategory.NotFound", $"Product category '{categoryId}' does not exist.");

    public static Error CodeInUse(string categoryCode)
        => Error.Conflict("ProductCategory.CodeInUse", $"Category code '{categoryCode}' is already in use.", categoryCode);

    public static Error ParentNotAvailable(Guid parentCategoryId)
        => Error.Conflict("ProductCategory.ParentNotAvailable",
            $"Parent category '{parentCategoryId}' does not exist or is inactive.");
}
