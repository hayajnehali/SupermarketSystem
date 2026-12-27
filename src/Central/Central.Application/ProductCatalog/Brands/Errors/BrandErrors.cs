using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Brands.Errors;

/// <summary>
/// أخطاء حالات استخدام العلامات التجارية.
/// </summary>
internal static class BrandErrors
{
    public const string RuleViolation = "Brand.RuleViolation";

    public static Error NotFound(Guid brandId)
        => Error.NotFound("Brand.NotFound", $"Brand '{brandId}' does not exist.");

    public static Error CodeInUse(string brandCode)
        => Error.Conflict("Brand.CodeInUse", $"Brand code '{brandCode}' is already in use.", brandCode);
}
