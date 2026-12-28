namespace Central.Application.Procurement.Suppliers.Requests;

/// <summary>Why the supplier is suspended.</summary>
public sealed record SupplierSuspensionRequest(string Reason);
