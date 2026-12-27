using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Countries.Errors;

/// <summary>
/// أخطاء حالات استخدام الدول.
/// </summary>
internal static class CountryErrors
{
    public const string RuleViolation = "Country.RuleViolation";

    public static Error NotFound(Guid countryId)
        => Error.NotFound("Country.NotFound", $"Country '{countryId}' does not exist.");

    public static Error CodeInUse(string countryCode)
        => Error.Conflict("Country.CodeInUse", $"Country code '{countryCode}' is already in use.", countryCode);
}
