namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>New details of a supplier; the code never changes.</summary>
public sealed record UpdateSupplierRequest(
    string LegalName, string? Email = null, string? Phone = null, string? Address = null);
