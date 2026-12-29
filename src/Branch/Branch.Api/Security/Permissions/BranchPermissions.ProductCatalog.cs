namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات قراءة منتجات الفرع.
/// </summary>
public static partial class BranchPermissions
{
    private static readonly string[] ProductCatalog = [Products.View];

    public static class Products
    {
        public const string View = Prefix + "products.view";
    }
}
