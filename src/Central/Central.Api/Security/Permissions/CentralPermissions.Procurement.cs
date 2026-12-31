namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات وحدة الموردين والمشتريات.
/// </summary>
public static partial class CentralPermissions
{
    private static readonly string[] Procurement =
    [
        Suppliers.View, Suppliers.Create, Suppliers.Update, Suppliers.Approve, Suppliers.Suspend, Suppliers.ManagePrices,
        PurchaseOrders.View, PurchaseOrders.Create, PurchaseOrders.Approve, PurchaseOrders.Cancel,
        PurchaseReceipts.View, PurchaseReceipts.DecideExcess
    ];

    // Suspend also covers reactivation; Update covers contacts, product identifiers and return terms.
    public static class Suppliers
    {
        public const string View = Prefix + "suppliers.view";
        public const string Create = Prefix + "suppliers.create";
        public const string Update = Prefix + "suppliers.update";
        public const string Approve = Prefix + "suppliers.approve";
        public const string Suspend = Prefix + "suppliers.suspend";
        public const string ManagePrices = Prefix + "suppliers.manage-prices";
    }

    // Create also covers changing a draft; Approve also covers amending an approved order.
    public static class PurchaseOrders
    {
        public const string View = Prefix + "purchase-orders.view";
        public const string Create = Prefix + "purchase-orders.create";
        public const string Approve = Prefix + "purchase-orders.approve";
        public const string Cancel = Prefix + "purchase-orders.cancel";
    }

    // Receipts are recorded in the branches; Central only decides on their excess.
    public static class PurchaseReceipts
    {
        public const string View = Prefix + "purchase-receipts.view";
        public const string DecideExcess = Prefix + "purchase-receipts.decide-excess";
    }
}
