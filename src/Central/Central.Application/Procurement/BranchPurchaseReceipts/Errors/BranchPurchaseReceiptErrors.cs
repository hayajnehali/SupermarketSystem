using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Errors;

/// <summary>
/// أخطاء استلامات الفروع في المركز.
/// </summary>
public static class BranchPurchaseReceiptErrors
{
    public const string RuleViolation = "PurchaseReceipt.RuleViolation";

    public static Error NotFound(Guid purchaseReceiptId) => Error.NotFound(
        "PurchaseReceipt.NotFound", $"Purchase receipt '{purchaseReceiptId}' does not exist.");

    public static Error QuantityTooPrecise(int lineIndex, int decimals) => Error.Validation(
        ValidationMessageKeys.TooManyDecimals, "The quantity has more decimals than its unit allows.",
        $"Lines[{lineIndex}].ApprovedQuantity", decimals);
}
