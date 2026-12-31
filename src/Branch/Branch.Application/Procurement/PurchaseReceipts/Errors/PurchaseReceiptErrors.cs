using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Procurement.PurchaseReceipts.Errors;

/// <summary>
/// أخطاء استلام البضاعة؛ أخطاء البنود تحمل موقع البند في الطلب.
/// </summary>
public static class PurchaseReceiptErrors
{
    public const string RuleViolation = "PurchaseReceipt.RuleViolation";

    public static Error NotFound(Guid purchaseReceiptId) => Error.NotFound(
        "PurchaseReceipt.NotFound", $"Purchase receipt '{purchaseReceiptId}' does not exist.");

    public static Error OrderLineNotFound(string field) => Error.Conflict(
        "PurchaseReceipt.OrderLineNotFound", "The line does not belong to the current revision of the order.") with { Field = field };

    public static Error ProductNotReceived(string field) => Error.Conflict(
        "PurchaseReceipt.ProductNotReceived", "The product has not arrived from Central yet.") with { Field = field };

    /// <summary>Stock is counted in the base unit, so an order unit without a conversion cannot be received.</summary>
    public static Error NoConversion(string field) => Error.Conflict(
        "PurchaseReceipt.NoConversion", "The order unit has no current conversion to the inventory base unit.") with { Field = field };

    public static Error InexactConversion(string field) => Error.Validation(
        "PurchaseReceipt.InexactConversion", "The quantity does not give a valid quantity of the inventory base unit.", field);
}
