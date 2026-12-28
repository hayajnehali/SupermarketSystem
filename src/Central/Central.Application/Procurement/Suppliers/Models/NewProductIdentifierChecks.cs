namespace Central.Application.Procurement.Suppliers.Models;

/// <summary>
/// Whether the supplier already uses the code or the barcode; both stay reserved after deactivation (TD-55).
/// </summary>
public sealed record NewProductIdentifierChecks(bool CodeIsUsed, bool BarcodeIsUsed);
