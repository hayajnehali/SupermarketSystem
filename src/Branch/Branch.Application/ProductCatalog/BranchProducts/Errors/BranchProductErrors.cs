using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.ProductCatalog.BranchProducts.Errors;

/// <summary>
/// أخطاء قراءة منتجات الفرع.
/// </summary>
public static class BranchProductErrors
{
    public static readonly Error ActiveBarcodeNotFound = Error.NotFound(
        "Product.ActiveBarcodeNotFound", "No product in this branch has this active barcode.");

    public static Error NotFound(Guid productId) => Error.NotFound(
        "Product.NotFound", $"Product '{productId}' does not exist in this branch.");
}
