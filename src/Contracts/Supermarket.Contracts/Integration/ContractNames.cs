namespace Supermarket.Contracts.Integration;

/// <summary>
/// يوفّر الأسماء الثابتة لأحداث ورسائل التكامل بين النظام المركزي والفروع؛ تبقى هذه المعرّفات التقنية غير مترجمة لضمان ثبات العقود.
/// </summary>
public static class ContractNames
{
    public const string BranchAccessSnapshotPublished = "branch.access-snapshot.published";
    public const string CatalogProductProjectionPublished = "catalog.product-projection.published";
    public const string PriceVersionPublished = "pricing.price-version.published";
    public const string PurchaseOrderApproved = "procurement.purchase-order.approved";
    public const string PurchaseReceiptSubmitted = "procurement.purchase-receipt.submitted";
    public const string PurchaseReceiptDecisionIssued = "procurement.purchase-receipt.decision-issued";
    public const string SalesInvoiceCompleted = "sales.invoice.completed";
    public const string CashierShiftCounted = "sales.cashier-shift.counted";
    public const string StockReservationRequested = "inventory.stock-reservation.requested";
    public const string StockReservationResult = "inventory.stock-reservation.result";
    public const string CentralCommandIssued = "sync.central-command.issued";
    public const string BranchCommandAcknowledged = "sync.branch-command.acknowledged";
}