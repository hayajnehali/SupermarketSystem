using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Sales.BranchSalesInvoices.Filters;

/// <summary>Search criteria for the invoices of all branches; the end of the period is exclusive.</summary>
public sealed class BranchSalesInvoiceFilter : BaseFilter
{
    public Guid? BranchId { get; init; }
    public Guid? CashierShiftId { get; init; }
    public Guid? CashierEmployeeId { get; init; }
    /// <summary>A part of the number is enough.</summary>
    public string? InvoiceNumber { get; init; }
    /// <summary>True for invoices with an issue that nobody resolved yet.</summary>
    public bool? HasOpenIssues { get; init; }
    public DateTime? CompletedFromUtc { get; init; }
    public DateTime? CompletedToUtc { get; init; }
}
