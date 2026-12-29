namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات قراءة أوامر شراء الفرع.
/// </summary>
public static partial class BranchPermissions
{
    private static readonly string[] Procurement = [PurchaseOrders.View, PurchaseOrders.ViewPrices];

    // ViewPrices only adds the purchase prices to an order; opening the order needs View.
    public static class PurchaseOrders
    {
        public const string View = Prefix + "purchase-orders.view";
        public const string ViewPrices = Prefix + "purchase-orders.view-prices";
    }
}
