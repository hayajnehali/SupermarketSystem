namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>A contact person of the supplier.</summary>
public sealed record SupplierContactResponse(
    Guid Id, string ContactName, string? Position, string? Phone, string? Email, bool IsPrimary, bool IsActive);
