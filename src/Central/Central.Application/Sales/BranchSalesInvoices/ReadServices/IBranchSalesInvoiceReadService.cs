using Central.Application.Sales.BranchSalesInvoices.DTOs;
using Central.Application.Sales.BranchSalesInvoices.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Sales.BranchSalesInvoices.ReadServices;

/// <summary>Read-only queries on the invoices of all branches.</summary>
public interface IBranchSalesInvoiceReadService
{
    Task<Result<PagedResult<BranchSalesInvoiceSummaryResponse>>> SearchAsync(BranchSalesInvoiceFilter filter, CancellationToken cancellationToken);

    /// <param name="includeCosts">False leaves the costs empty.</param>
    Task<Result<BranchSalesInvoiceResponse>> GetAsync(Guid salesInvoiceId, bool includeCosts, CancellationToken cancellationToken);
}
