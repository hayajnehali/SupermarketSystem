using Central.Application.Sales.BranchSalesInvoices.DTOs;
using Central.Application.Sales.BranchSalesInvoices.Errors;
using Central.Application.Sales.BranchSalesInvoices.Filters;
using Central.Application.Sales.BranchSalesInvoices.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.RegisteredDevices;
using Central.Domain.Sales.BranchSalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Sales.BranchSalesInvoices.ReadServices;

/// <summary>
/// ينفّذ البحث في فواتير الفروع وقراءتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class BranchSalesInvoiceReadService(
    IBaseRepository<BranchSalesInvoice> invoices,
    IBaseRepository<Branch> branches,
    IBaseRepository<Employee> employees,
    IBaseRepository<RegisteredDevice> devices) : IBranchSalesInvoiceReadService
{
    public async Task<Result<PagedResult<BranchSalesInvoiceSummaryResponse>>> SearchAsync(
        BranchSalesInvoiceFilter filter, CancellationToken cancellationToken)
    {
        var query = invoices.Query().AsNoTracking();
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.BranchId == branchId);
        if (filter.CashierShiftId is { } shiftId)
            query = query.Where(x => x.CashierShiftId == shiftId);
        if (filter.CashierEmployeeId is { } cashierId)
            query = query.Where(x => x.CashierEmployeeId == cashierId);
        if (SearchTerm.Normalize(filter.InvoiceNumber) is { } number)
            query = query.Where(x => x.InvoiceNumber.Contains(number));
        if (filter.HasOpenIssues is { } open)
            query = query.Where(x => (x.Issues != SalesInvoiceIssues.None && x.IssuesResolvedAtUtc == null) == open);
        if (filter.CompletedFromUtc is { } from)
            query = query.Where(x => x.CompletedAtUtc >= from);
        if (filter.CompletedToUtc is { } to)
            query = query.Where(x => x.CompletedAtUtc < to);

        var allEmployees = employees.Query();
        var page = await query.OrderByDescending(x => x.CompletedAtUtc).ThenBy(x => x.Id)
            .Join(branches.Query(), x => x.BranchId, b => b.Id, (x, b) => new BranchSalesInvoiceSummaryResponse(
                x.SalesInvoiceId, b.Id, b.Name, x.InvoiceNumber, x.CompletedAtUtc, x.CashierShiftId, x.CashierEmployeeId,
                allEmployees.Where(e => e.Id == x.CashierEmployeeId).Select(e => e.FullName).FirstOrDefault(), x.TotalAmount,
                x.Issues != SalesInvoiceIssues.None && x.IssuesResolvedAtUtc == null))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchSalesInvoiceSummaryResponse>>.Success(page);
    }

    // Split query: one joined query would multiply the lines by the payments.
    public async Task<Result<BranchSalesInvoiceResponse>> GetAsync(Guid salesInvoiceId, bool includeCosts, CancellationToken cancellationToken)
    {
        var allEmployees = employees.Query();
        var allDevices = devices.Query();
        return await invoices.Query().AsNoTracking()
            .Where(x => x.SalesInvoiceId == salesInvoiceId)
            .Join(branches.Query(), x => x.BranchId, b => b.Id, (x, b) => new { Invoice = x, Branch = b })
            .Select(x => new BranchSalesInvoiceResponse(
                x.Invoice.SalesInvoiceId, x.Branch.Id, x.Branch.Name, x.Invoice.InvoiceNumber, x.Invoice.CompletedAtUtc, x.Invoice.CashierShiftId,
                x.Invoice.CashierEmployeeId,
                allEmployees.Where(e => e.Id == x.Invoice.CashierEmployeeId).Select(e => e.FullName).FirstOrDefault(),
                x.Invoice.PosDeviceId, allDevices.Where(d => d.Id == x.Invoice.PosDeviceId).Select(d => d.DeviceCode).FirstOrDefault(),
                x.Invoice.CurrencyCode, x.Invoice.SubtotalAmount, x.Invoice.DiscountAmount, x.Invoice.TotalAmount,
                includeCosts ? x.Invoice.Lines.Sum(l => l.CostAmount) : null,
                x.Invoice.Issues == SalesInvoiceIssues.None ? null : new InvoiceIssuesResponse(
                    (x.Invoice.Issues & SalesInvoiceIssues.UnknownProduct) != 0, (x.Invoice.Issues & SalesInvoiceIssues.DuplicateNumber) != 0,
                    (x.Invoice.Issues & SalesInvoiceIssues.AmountsDoNotMatch) != 0, x.Invoice.IssuesResolvedAtUtc,
                    x.Invoice.IssuesResolvedByEmployeeId, x.Invoice.IssuesResolutionNote),
                x.Invoice.Lines.OrderBy(l => l.LineNumber)
                    .Select(l => new BranchSalesInvoiceLineResponse(
                        l.LineNumber, l.ProductId, l.Sku, l.ProductName, l.UnitName, l.UnitCode, l.Quantity, l.UnitPrice, l.DiscountAmount,
                        l.NetLineAmount, l.IsWeightTypedIn, includeCosts ? l.CostAmount : null))
                    .ToList(),
                x.Invoice.Payments.OrderBy(p => p.Id)
                    .Select(p => new BranchInvoicePaymentResponse(p.PaymentMethodId, p.Amount, p.CashReceivedAmount, p.CashReceivedAmount - p.Amount))
                    .ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BranchSalesInvoiceResponse>.Success(found)
            : Result<BranchSalesInvoiceResponse>.Failure(BranchSalesInvoiceErrors.NotFound(salesInvoiceId));
    }
}
