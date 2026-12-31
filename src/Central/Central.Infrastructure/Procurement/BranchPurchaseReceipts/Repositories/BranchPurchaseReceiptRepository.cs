using Central.Application.Procurement.BranchPurchaseReceipts.Models;
using Central.Application.Procurement.BranchPurchaseReceipts.Repositories;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.BranchPurchaseReceipts.Repositories;

/// <summary>
/// يحمّل استلامات الصفحة دفعة واحدة، ويجمع ما استُلم من أوامرها، دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchPurchaseReceiptRepository(
    IBaseRepository<BranchPurchaseReceipt> repository, IBaseRepository<Product> products) : IBranchPurchaseReceiptRepository
{
    public async Task<IReadOnlyDictionary<Guid, BranchPurchaseReceipt>> GetByReceiptIdsAsync(
        IReadOnlyCollection<Guid> purchaseReceiptIds, CancellationToken cancellationToken)
        => await repository.Query().Include(x => x.Lines)
            .Where(x => purchaseReceiptIds.Contains(x.PurchaseReceiptId))
            .ToDictionaryAsync(x => x.PurchaseReceiptId, cancellationToken);

    public async Task<IReadOnlyList<ReceivedOrderQuantity>> GetReceivedQuantitiesAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken)
        => await repository.Query().AsNoTracking()
            .Where(x => purchaseOrderIds.Contains(x.PurchaseOrderId))
            .SelectMany(x => x.Lines, (x, l) => new { x.PurchaseOrderId, l.PurchaseOrderLineId, l.ReceivedQuantity, l.ExcessQuantity })
            .GroupBy(x => new { x.PurchaseOrderId, x.PurchaseOrderLineId })
            .Select(g => new ReceivedOrderQuantity(
                g.Key.PurchaseOrderId, g.Key.PurchaseOrderLineId, g.Sum(x => x.ReceivedQuantity - x.ExcessQuantity)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, byte>> GetUnitPrecisionsAsync(
        IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken)
        => await products.Query().AsNoTracking()
            .SelectMany(x => x.Units)
            .Where(x => productUnitIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.QuantityPrecision, cancellationToken);

    public void Add(BranchPurchaseReceipt receipt) => repository.Add(receipt);
}
