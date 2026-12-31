using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Pricing.PriceVersions.Errors;

/// <summary>
/// أخطاء حالات استخدام قائمة الأسعار؛ خطأ السعر يحمل موقعه في الطلب.
/// </summary>
public static class PriceVersionErrors
{
    public const string RuleViolation = "PriceVersion.RuleViolation";

    public static readonly Error PriceNotAvailable = Error.Conflict(
        "PriceVersion.PriceNotAvailable", "A product or unit of the price list can no longer be sold.");

    public static Error NotFound(Guid priceVersionId)
        => Error.NotFound("PriceVersion.NotFound", $"Price list '{priceVersionId}' does not exist.");

    public static Error UnitNotSellable(int priceIndex)
        => Error.Conflict("PriceVersion.UnitNotSellable",
            "The product or its unit does not exist, is not active or is not for sale.") with { Field = $"Prices[{priceIndex}].ProductUnitId" };
}
