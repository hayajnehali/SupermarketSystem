namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات الفرع التي يمنحها المركز للأدوار ولا يفرضها؛ يفرضها Branch.Api، ويجب أن يطابق كل اسم هنا الاسم المعرّف هناك.
/// </summary>
public static class BranchPermissionNames
{
    /// <summary>Permission names by the module code stored with them.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> ByModule => new Dictionary<string, IReadOnlyCollection<string>>
    {
        ["procurement"] = ["branch.purchase-orders.view", "branch.purchase-orders.view-prices"],
        ["product-catalog"] = ["branch.products.view"]
    };
}
