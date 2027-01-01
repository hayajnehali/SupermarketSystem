using Branch.Application.Pos.Sales.SalesInvoices.DTOs;
using Branch.Application.Pos.Sales.SalesInvoices.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Pos.Sales.SalesInvoices.ReadServices;

/// <summary>Read-only queries on completed invoices.</summary>
public interface ISalesInvoiceReadService
{
    Task<Result<PagedResult<SalesInvoiceSummaryResponse>>> SearchAsync(SalesInvoiceFilter filter, CancellationToken cancellationToken);

    /// <param name="includeCosts">False leaves the costs empty.</param>
    Task<Result<SalesInvoiceResponse>> GetAsync(Guid salesInvoiceId, bool includeCosts, CancellationToken cancellationToken);
}
