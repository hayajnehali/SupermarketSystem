namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات الفرع التي يمنحها المركز للأدوار ولا يفرضها؛ يفرضها Branch.Api، ويجب أن يطابق كل اسم هنا الاسم المعرّف هناك.
/// </summary>
public static class BranchPermissionNames
{
    /// <summary>Permission names by the module code stored with them.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> ByModule => new Dictionary<string, IReadOnlyCollection<string>>
    {
        ["inventory"] =
        [
            "branch.warehouses.view", "branch.warehouses.manage",
            "branch.stock.view", "branch.stock.view-costs", "branch.stock.enter-opening", "branch.stock.transfer",
            "branch.quarantines.create", "branch.quarantines.release"
        ],
        ["pos"] =
        [
            "branch.cashier-shifts.work", "branch.cashier-shifts.view", "branch.cashier-shifts.close-for-others",
            "branch.cashier-shifts.move-cash", "branch.sales-invoices.create", "branch.sales-invoices.view"
        ],
        ["procurement"] =
        [
            "branch.purchase-orders.view", "branch.purchase-orders.view-prices",
            "branch.purchase-receipts.view", "branch.purchase-receipts.create", "branch.purchase-receipts.return-excess"
        ],
        ["product-catalog"] = ["branch.products.view"]
    };
}
