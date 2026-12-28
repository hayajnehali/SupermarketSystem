using Central.Domain.Procurement.Suppliers;

namespace Central.Application.Procurement.Suppliers.DTOs;

/// <summary>A supplier in search results.</summary>
public sealed record SupplierSummaryResponse(Guid Id, string SupplierCode, string LegalName, SupplierStatus Status);
