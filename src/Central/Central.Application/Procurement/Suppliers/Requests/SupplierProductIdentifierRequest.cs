namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>The supplier's own code or barcode for a product; at least one of them is required.</summary>
public sealed record SupplierProductIdentifierRequest(
    Guid? ProductUnitId = null, string? SupplierProductCode = null, string? SupplierBarcode = null);
