using Branch.Application.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Domain.Pos.Payments.PaymentTransactions;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Sales.SalesInvoices.ReadServices;

/// <summary>
/// يقرأ الفواتير المكتملة التي لم يؤكد المركز حفظها بعد، مع بنودها وتكلفتها ودفعاتها.
/// </summary>
public sealed class SalesInvoiceChangeReadService(
    IBaseRepository<SalesInvoice> invoices, IBaseRepository<PaymentTransaction> payments) : ISalesInvoiceChangeReadService
{
    public async Task<BranchChangesPage<SalesInvoiceContent>> GetCompletedInvoicesAsync(long knownSequence, CancellationToken cancellationToken)
    {
        var completed = invoices.Query().AsNoTracking().Where(x => x.Status == SalesInvoiceStatus.Completed);
        var page = await ChangeFeed.ReadChangedPageAsync(completed,
            completed.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) }), knownSequence, cancellationToken);
        var allPayments = payments.Query();
        // Split query: one joined query would multiply the lines by the payments.
        var items = page.AggregateIds.Count == 0 ? [] : await completed
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.SequenceYear).ThenBy(x => x.SequenceNumber)
            .Select(x => new SalesInvoiceContent(
                x.Id, x.InvoiceNumber, x.SequenceYear, x.SequenceNumber, x.CashierShiftId, x.CashierEmployeeId, x.PosDeviceId, x.CompletedAtUtc!.Value, x.CurrencyCode,
                x.SubtotalAmount, x.DiscountAmount, x.FinalAmount,
                x.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesInvoiceLineContent(
                    l.LineNumber, l.ProductId, l.ProductUnitId, l.Sku, l.ProductName.Arabic, l.ProductName.English,
                    l.UnitName.Arabic, l.UnitName.English, l.UnitCode, l.Quantity, l.BaseQuantity, l.UnitPrice, l.DiscountAmount, l.NetLineAmount,
                    x.BatchIssues.Where(b => b.SalesInvoiceLineId == l.Id).Sum(b => b.CostAmount), l.WeightSource == WeightSource.Manual)).ToList(),
                allPayments.Where(p => p.SourceType == PaymentSourceType.PosInvoice && p.SourceTransactionId == x.Id)
                    .OrderBy(p => p.ConfirmedAtUtc).ThenBy(p => p.Id)
                    .Select(p => new SalesInvoicePaymentContent(p.Id, p.PaymentMethodId, p.Amount, p.CashReceivedAmount)).ToList()))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        return new BranchChangesPage<SalesInvoiceContent>(items, page.Sequence, page.HasMore);
    }
}
