namespace Central.Application.Sales.BranchSalesInvoices.DTOs;

/// <summary>مشاكل الفاتورة، وكيف حُلّت إذا نظر فيها موظف.</summary>
public sealed record InvoiceIssuesResponse(
    bool HasUnknownProduct, bool HasDuplicateNumber, bool HasAmountsThatDoNotMatch,
    DateTime? ResolvedAtUtc, Guid? ResolvedByEmployeeId, string? ResolutionNote);
