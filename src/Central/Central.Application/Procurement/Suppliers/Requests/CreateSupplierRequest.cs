namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>Input for a new supplier, which waits for approval.</summary>
public sealed record CreateSupplierRequest(
    string SupplierCode, string LegalName, string? Email = null, string? Phone = null, string? Address = null);
