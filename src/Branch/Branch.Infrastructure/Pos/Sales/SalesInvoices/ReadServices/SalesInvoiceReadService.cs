using Branch.Application.Pos.Sales.SalesInvoices.DTOs;
using Branch.Application.Pos.Sales.SalesInvoices.Errors;
using Branch.Application.Pos.Sales.SalesInvoices.Filters;
using Branch.Application.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Sales.SalesInvoices.ReadServices;

/// <summary>
/// ينفّذ البحث عن فواتير الفرع وقراءتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class SalesInvoiceReadService(
    IBaseRepository<SalesInvoice> invoices, IBaseRepository<PaymentTransaction> payments) : ISalesInvoiceReadService
{
    public async Task<Result<PagedResult<SalesInvoiceSummaryResponse>>> SearchAsync(
        SalesInvoiceFilter filter, CancellationToken cancellationToken)
    {
        var query = invoices.Query().AsNoTracking().Where(x => x.Status == SalesInvoiceStatus.Completed);
        if (SearchTerm.Normalize(filter.InvoiceNumber) is { } number)
            query = query.Where(x => x.InvoiceNumber.Contains(number));
        if (filter.CashierShiftId is { } shiftId)
            query = query.Where(x => x.CashierShiftId == shiftId);
        if (filter.CompletedFromUtc is { } from)
            query = query.Where(x => x.CompletedAtUtc >= from);
        if (filter.CompletedToUtc is { } to)
            query = query.Where(x => x.CompletedAtUtc < to);

        var page = await query.OrderByDescending(x => x.CompletedAtUtc).ThenBy(x => x.Id)
            .Select(x => new SalesInvoiceSummaryResponse(
                x.Id, x.InvoiceNumber, x.CompletedAtUtc!.Value, x.CashierShiftId, x.CashierEmployeeId, x.FinalAmount))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SalesInvoiceSummaryResponse>>.Success(page);
    }

    // Split query: one joined query would multiply the lines by the payments.
    public async Task<Result<SalesInvoiceResponse>> GetAsync(Guid salesInvoiceId, bool includeCosts, CancellationToken cancellationToken)
    {
        var allPayments = payments.Query();
        return await invoices.Query().AsNoTracking()
            .Where(x => x.Id == salesInvoiceId && x.Status == SalesInvoiceStatus.Completed)
            .Select(x => new SalesInvoiceResponse(
                x.Id, x.InvoiceNumber, x.CompletedAtUtc!.Value, x.CashierShiftId, x.CashierEmployeeId, x.PosDeviceId, x.CurrencyCode,
                x.SubtotalAmount, x.DiscountAmount, x.FinalAmount,
                x.Lines.OrderBy(l => l.LineNumber)
                    .Select(l => new SalesInvoiceLineResponse(
                        l.LineNumber, l.ProductId, l.ProductUnitId, l.Sku, l.ProductName, l.UnitName, l.UnitCode, l.Quantity, l.UnitPrice,
                        l.NetLineAmount, l.WeightSource,
                        includeCosts ? x.BatchIssues.Where(b => b.SalesInvoiceLineId == l.Id).Sum(b => b.CostAmount) : null))
                    .ToList(),
                allPayments.Where(p => p.SourceType == PaymentSourceType.PosInvoice && p.SourceTransactionId == x.Id)
                    .OrderBy(p => p.ConfirmedAtUtc).ThenBy(p => p.Id)
                    .Select(p => new InvoicePaymentResponse(p.PaymentMethodId, p.Amount, p.CashReceivedAmount, p.CashReceivedAmount - p.Amount))
                    .ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<SalesInvoiceResponse>.Success(found)
            : Result<SalesInvoiceResponse>.Failure(SalesInvoiceErrors.NotFound(salesInvoiceId));
    }
}
