using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.PurchaseOrders.Errors;

/// <summary>
/// أخطاء حالات استخدام أمر الشراء؛ أخطاء البنود تحمل موقع البند في الطلب.
/// </summary>
public static class PurchaseOrderErrors
{
    public const string RuleViolation = "PurchaseOrder.RuleViolation";

    public static readonly Error SupplierNotFound = Error.Conflict(
        "PurchaseOrder.SupplierNotFound", "The supplier does not exist.");

    public static readonly Error BranchNotAvailable = Error.Conflict(
        "PurchaseOrder.BranchNotAvailable", "The receiving branch does not exist or is suspended.");

    public static readonly Error LineNotAvailable = Error.Conflict(
        "PurchaseOrder.LineNotAvailable", "A product or unit of the order is no longer available.");

    public static Error NotFound(Guid purchaseOrderId)
        => Error.NotFound("PurchaseOrder.NotFound", $"Purchase order '{purchaseOrderId}' does not exist.");

    public static Error RevisionNotFound(int revisionNumber)
        => Error.NotFound("PurchaseOrder.RevisionNotFound", $"Revision {revisionNumber} of the order does not exist.");

    public static Error ProductNotAvailable(int lineIndex)
        => Error.Conflict("PurchaseOrder.ProductNotAvailable",
            "The product or its unit does not exist or is not active.") with { Field = $"Lines[{lineIndex}].ProductUnitId" };

    public static Error QuantityTooPrecise(int lineIndex, int decimals)
        => Error.Validation(decimals == 0 ? "PurchaseOrder.WholeQuantityRequired" : ValidationMessageKeys.TooManyDecimals,
            "The quantity has more decimals than its unit allows.", $"Lines[{lineIndex}].OrderedQuantity", decimals);

    public static Error PriceRequired(int lineIndex)
        => Error.Validation("PurchaseOrder.PriceRequired",
            "The supplier has no current price for this unit, so the order needs one.", $"Lines[{lineIndex}].UnitPurchasePrice");
}
