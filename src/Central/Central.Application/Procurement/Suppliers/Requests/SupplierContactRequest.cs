namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>Input for a contact person of the supplier.</summary>
public sealed record SupplierContactRequest(
    string ContactName, string? Position = null, string? Phone = null, string? Email = null, bool IsPrimary = false);
