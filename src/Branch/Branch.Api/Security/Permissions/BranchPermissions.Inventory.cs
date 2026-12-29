namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات مخزون الفرع.
/// </summary>
public static partial class BranchPermissions
{
    private static readonly string[] Inventory =
    [
        Warehouses.View, Warehouses.Manage,
        Stock.View, Stock.ViewCosts, Stock.EnterOpening, Stock.Transfer,
        Quarantines.Create, Quarantines.Release
    ];

    // Manage covers creating and deactivating warehouses and their locations.
    public static class Warehouses
    {
        public const string View = Prefix + "warehouses.view";
        public const string Manage = Prefix + "warehouses.manage";
    }

    // View also covers movements and quarantines; ViewCosts only adds the unit costs to them.
    public static class Stock
    {
        public const string View = Prefix + "stock.view";
        public const string ViewCosts = Prefix + "stock.view-costs";
        public const string EnterOpening = Prefix + "stock.enter-opening";
        public const string Transfer = Prefix + "stock.transfer";
    }

    // Release returns goods to sale, so it is separate from Create.
    public static class Quarantines
    {
        public const string Create = Prefix + "quarantines.create";
        public const string Release = Prefix + "quarantines.release";
    }
}
