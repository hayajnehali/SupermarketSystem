namespace Central.Application.Sales.BranchSalesInvoices.Requests;

/// <summary>What the employee found out about the issues of an invoice.</summary>
public sealed record InvoiceIssueResolutionRequest(string Note);
