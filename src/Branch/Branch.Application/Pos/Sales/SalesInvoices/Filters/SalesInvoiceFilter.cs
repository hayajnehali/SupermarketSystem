using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Pos.Sales.SalesInvoices.Filters;

/// <summary>Search criteria for invoices; the end of the period is exclusive.</summary>
public sealed class SalesInvoiceFilter : BaseFilter
{
    /// <summary>A part of the number is enough.</summary>
    public string? InvoiceNumber { get; init; }
    public Guid? CashierShiftId { get; init; }
    public DateTime? CompletedFromUtc { get; init; }
    public DateTime? CompletedToUtc { get; init; }
}
