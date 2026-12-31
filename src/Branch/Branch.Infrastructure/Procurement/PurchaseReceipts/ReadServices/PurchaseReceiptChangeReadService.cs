using Branch.Application.Procurement.PurchaseReceipts.ReadServices;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Domain.Procurement.PurchaseReceipts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.ReadServices;

/// <summary>
/// يقرأ الاستلامات التي تغيّرت لإرسالها إلى المركز؛ صف الاستلام نفسه يتغير مع كل قرار أو إعادة.
/// </summary>
public sealed class PurchaseReceiptChangeReadService(IBaseRepository<PurchaseReceipt> receipts) : IPurchaseReceiptChangeReadService
{
    public async Task<BranchChangesPage<PurchaseReceiptContent>> GetChangedReceiptsAsync(long knownSequence, CancellationToken cancellationToken)
    {
        var submitted = receipts.Query().AsNoTracking().Where(x => x.PurchaseOrderId != null && x.Status != PurchaseReceiptStatus.Draft);
        var page = await ChangeFeed.ReadChangedPageAsync(submitted,
            submitted.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) }), knownSequence, cancellationToken);
        var items = page.AggregateIds.Count == 0 ? [] : await submitted
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.Id)
            .Select(x => new PurchaseReceiptContent(
                x.Id, x.PurchaseOrderId!.Value, x.PurchaseOrderRevisionNumber!.Value, x.DeliveryNoteNumber, x.ReceivedAtUtc!.Value,
                x.ReceivedByEmployeeId!.Value, x.ExcessReturnedAtUtc,
                x.Lines.Select(l => new PurchaseReceiptLineContent(
                    l.Id, l.PurchaseOrderLineId!.Value, l.ProductId, l.ProductUnitId, l.ReceivedQuantity, l.ExcessQuantity, l.UnitCost,
                    l.ExpiryDate, l.BatchCode)).ToList()))
            .ToListAsync(cancellationToken);
        return new BranchChangesPage<PurchaseReceiptContent>(items, page.Sequence, page.HasMore);
    }
}
