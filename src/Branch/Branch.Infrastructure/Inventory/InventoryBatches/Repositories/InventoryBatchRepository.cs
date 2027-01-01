using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Domain.Inventory.InventoryBatches;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryBatches.Repositories;

/// <summary>
/// يفوّض عمليات دفعة المخزون للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InventoryBatchRepository(IBaseRepository<InventoryBatch> repository) : IInventoryBatchRepository
{
    public Task<InventoryBatch?> GetByIdAsync(Guid inventoryBatchId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(inventoryBatchId, cancellationToken);

    public async Task<IReadOnlyList<InventoryBatch>> GetByIdsAsync(
        IReadOnlyCollection<Guid> inventoryBatchIds, CancellationToken cancellationToken)
        => await repository.Query().Where(x => inventoryBatchIds.Contains(x.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, InventoryBatch>> GetByReceiptLineIdsAsync(
        IReadOnlyCollection<Guid> receiptLineIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => x.SourcePurchaseReceiptLineId != null && receiptLineIds.Contains(x.SourcePurchaseReceiptLineId.Value))
            .ToDictionaryAsync(x => x.SourcePurchaseReceiptLineId!.Value, cancellationToken);

    public void Add(InventoryBatch batch) => repository.Add(batch);
}
