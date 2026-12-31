namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات أوامر الشراء واستلام البضاعة في الفرع.
/// </summary>
public static partial class BranchPermissions
{
    private static readonly string[] Procurement =
    [
        PurchaseOrders.View, PurchaseOrders.ViewPrices,
        PurchaseReceipts.View, PurchaseReceipts.Create, PurchaseReceipts.ReturnExcess
    ];

    // ViewPrices only adds the purchase prices to an order; opening the order needs View.
    public static class PurchaseOrders
    {
        public const string View = Prefix + "purchase-orders.view";
        public const string ViewPrices = Prefix + "purchase-orders.view-prices";
    }

    // ReturnExcess confirms that the excess which Central refused was handed back to the supplier.
    public static class PurchaseReceipts
    {
        public const string View = Prefix + "purchase-receipts.view";
        public const string Create = Prefix + "purchase-receipts.create";
        public const string ReturnExcess = Prefix + "purchase-receipts.return-excess";
    }
}
