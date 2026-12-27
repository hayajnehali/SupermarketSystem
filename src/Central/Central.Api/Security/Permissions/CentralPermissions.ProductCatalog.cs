namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات وحدة كتالوج المنتجات.
/// </summary>
public static partial class CentralPermissions
{
    private static readonly string[] ProductCatalog =
    [
        Products.View, Products.Create, Products.Update, Products.Deactivate,
        ProductCategories.View, ProductCategories.Create, ProductCategories.Update, ProductCategories.Deactivate,
        Brands.View, Brands.Create, Brands.Update, Brands.Deactivate,
        Countries.View, Countries.Create, Countries.Update, Countries.Deactivate
    ];

    // Create covers optional initial activation; Update covers activation, units, barcodes, conversions and components.
    public static class Products
    {
        public const string View = Prefix + "products.view";
        public const string Create = Prefix + "products.create";
        public const string Update = Prefix + "products.update";
        public const string Deactivate = Prefix + "products.deactivate";
    }

    public static class ProductCategories
    {
        public const string View = Prefix + "product-categories.view";
        public const string Create = Prefix + "product-categories.create";
        public const string Update = Prefix + "product-categories.update";
        public const string Deactivate = Prefix + "product-categories.deactivate";
    }

    public static class Brands
    {
        public const string View = Prefix + "brands.view";
        public const string Create = Prefix + "brands.create";
        public const string Update = Prefix + "brands.update";
        public const string Deactivate = Prefix + "brands.deactivate";
    }

    public static class Countries
    {
        public const string View = Prefix + "countries.view";
        public const string Create = Prefix + "countries.create";
        public const string Update = Prefix + "countries.update";
        public const string Deactivate = Prefix + "countries.deactivate";
    }
}
