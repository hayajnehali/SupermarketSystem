using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.Suppliers.Errors;

/// <summary>
/// أخطاء حالات استخدام المورد وما يتبعه.
/// </summary>
public static class SupplierErrors
{
    public const string RuleViolation = "Supplier.RuleViolation";

    public static readonly Error ProductNotFound = Error.Conflict(
        "Supplier.ProductNotFound", "The product does not exist, or the unit does not belong to it.");

    public static Error NotFound(Guid supplierId)
        => Error.NotFound("Supplier.NotFound", $"Supplier '{supplierId}' does not exist.");

    public static Error CodeInUse(string supplierCode)
        => Error.Conflict("Supplier.CodeInUse", $"Supplier code '{supplierCode}' is already in use.", supplierCode);

    public static Error ProductCodeInUse(string supplierProductCode)
        => Error.Conflict("Supplier.ProductCodeInUse", $"This supplier already uses the product code '{supplierProductCode}'.", supplierProductCode);

    public static Error ProductBarcodeInUse(string supplierBarcode)
        => Error.Conflict("Supplier.ProductBarcodeInUse", $"This supplier already uses the barcode '{supplierBarcode}'.", supplierBarcode);
}
