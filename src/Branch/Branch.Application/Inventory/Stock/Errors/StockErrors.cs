using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Stock.Errors;

/// <summary>
/// أخطاء عمليات المخزون المشتركة بين الرصيد الافتتاحي والنقل والعزل.
/// </summary>
public static class StockErrors
{
    public const string RuleViolation = "Stock.RuleViolation";

    public static readonly Error OpeningStockClosed = Error.Conflict(
        "Stock.OpeningStockClosed", "The product already has stock movements, so its opening stock can no longer be entered.");

    public static readonly Error ProductNotAvailable = Error.Conflict(
        "Stock.ProductNotAvailable", "The product does not exist in this branch or is not active.");

    public static readonly Error BatchNotFound = Error.Conflict(
        "Stock.BatchNotFound", "The batch has no stock in this location.");

    public static Error LocationNotAvailable(string field) => Error.Conflict(
        "Stock.LocationNotAvailable", "The location does not exist, is not active or belongs to another warehouse.") with { Field = field };

    public static Error QuantityTooPrecise(string field, int decimals) => Error.Validation(
        decimals == 0 ? "Stock.WholeQuantityRequired" : ValidationMessageKeys.TooManyDecimals,
        "The quantity has more decimals than its unit allows.", field, decimals);

    public static Error ExpiryDateRequired(string field) => Error.Validation(
        "Stock.ExpiryDateRequired", "The product is tracked by expiry, so the batch needs an expiry date.", field);
}
