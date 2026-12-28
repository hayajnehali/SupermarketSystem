using Central.Domain.Procurement.Suppliers;

namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>A supplier with its contacts and every version of its return terms; prices and identifiers have their own search.</summary>
public sealed record SupplierResponse(
    Guid Id,
    string SupplierCode,
    string LegalName,
    string? Email,
    string? Phone,
    string? Address,
    SupplierStatus Status,
    DateTime? ApprovedAtUtc,
    Guid? ApprovedByUserId,
    DateTime? SuspendedAtUtc,
    Guid? SuspendedByUserId,
    string? SuspensionReason,
    IReadOnlyList<SupplierContactResponse> Contacts,
    IReadOnlyList<SupplierReturnTermsResponse> ReturnTerms);
