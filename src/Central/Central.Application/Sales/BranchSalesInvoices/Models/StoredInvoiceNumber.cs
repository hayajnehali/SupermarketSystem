namespace Central.Application.Sales.BranchSalesInvoices.Models;

/// <summary>An invoice that Central already has; both values identify it within its branch.</summary>
public sealed record StoredInvoiceNumber(Guid SalesInvoiceId, Guid BranchId, string InvoiceNumber);
