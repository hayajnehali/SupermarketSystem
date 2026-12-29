using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Procurement.BranchPurchaseOrders.Errors;

/// <summary>
/// أخطاء قراءة أوامر شراء الفرع.
/// </summary>
public static class BranchPurchaseOrderErrors
{
    public static Error NotFound(Guid purchaseOrderId) => Error.NotFound(
        "PurchaseOrder.NotFound", $"Purchase order '{purchaseOrderId}' does not exist in this branch.");
}
