using Branch.Application.Procurement.PurchaseReceipts.Models;
using Branch.Application.Procurement.PurchaseReceipts.Repositories;
using Branch.Domain.Procurement.PurchaseReceipts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.Repositories;

/// <summary>
/// يحمّل الاستلامات مع بنودها، ويجمع ما استُلم سابقاً من الأمر في استعلام واحد، دون تنفيذ الحفظ.
/// </summary>
public sealed class PurchaseReceiptRepository(IBaseRepository<PurchaseReceipt> repository) : IPurchaseReceiptRepository
{
    public Task<PurchaseReceipt?> GetByIdAsync(Guid purchaseReceiptId, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == purchaseReceiptId, cancellationToken);

    public async Task<IReadOnlyList<PurchaseReceipt>> GetByIdsAsync(
        IReadOnlyCollection<Guid> purchaseReceiptIds, CancellationToken cancellationToken)
        => await repository.Query().Include(x => x.Lines).Where(x => purchaseReceiptIds.Contains(x.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReceivedOrderLine>> GetReceivedLinesAsync(Guid purchaseOrderId, CancellationToken cancellationToken)
        => await repository.Query().AsNoTracking()
            .Where(x => x.PurchaseOrderId == purchaseOrderId)
            .SelectMany(x => x.Lines, (x, l) => new { x.PurchaseOrderRevisionNumber, l.PurchaseOrderLineId, l.ReceivedQuantity, l.ExcessQuantity })
            .GroupBy(x => new { x.PurchaseOrderRevisionNumber, x.PurchaseOrderLineId })
            .Select(g => new ReceivedOrderLine(
                g.Key.PurchaseOrderRevisionNumber!.Value, g.Key.PurchaseOrderLineId!.Value, g.Sum(x => x.ReceivedQuantity - x.ExcessQuantity)))
            .ToListAsync(cancellationToken);

    public void Add(PurchaseReceipt receipt) => repository.Add(receipt);
}
