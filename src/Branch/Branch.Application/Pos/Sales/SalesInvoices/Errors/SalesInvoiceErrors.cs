using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Pos.Sales.SalesInvoices.Errors;

/// <summary>
/// أخطاء البيع؛ أخطاء البنود تحمل موقع البند في الطلب.
/// </summary>
public static class SalesInvoiceErrors
{
    public const string RuleViolation = "SalesInvoice.RuleViolation";

    public static readonly Error NothingToPay = Error.Conflict(
        "SalesInvoice.NothingToPay", "The total is zero after rounding, so there is nothing to sell.");

    public static Error NotFound(Guid salesInvoiceId) => Error.NotFound(
        "SalesInvoice.NotFound", $"Sales invoice '{salesInvoiceId}' does not exist.");

    public static Error NotForSale(string field) => Error.Conflict(
        "SalesInvoice.NotForSale", "The product or its unit does not exist in this branch, is not active or is not sold.") with { Field = field };

    public static Error NoPrice(string field) => Error.Conflict(
        "SalesInvoice.NoPrice", "The unit has no current selling price.") with { Field = field };

    public static Error PriceChanged(string field, decimal currentPrice) => Error.Conflict(
        "SalesInvoice.PriceChanged", $"The current price is {currentPrice}.", currentPrice) with { Field = field };

    public static Error WeightSourceRequired(string field) => Error.Validation(
        "SalesInvoice.WeightSourceRequired", "Say whether the weight came from the scale or was typed in.", field);

    public static Error WeightSourceNotAllowed(string field) => Error.Validation(
        "SalesInvoice.WeightSourceNotAllowed", "The unit is not sold by weight.", field);

    /// <summary>Stock is counted in the base unit, so a unit without a conversion cannot be sold.</summary>
    public static Error NoConversion(string field) => Error.Conflict(
        "SalesInvoice.NoConversion", "The unit has no current conversion to the inventory base unit.") with { Field = field };

    public static Error InexactConversion(string field) => Error.Validation(
        "SalesInvoice.InexactConversion", "The quantity does not give a valid quantity of the inventory base unit.", field);
}
