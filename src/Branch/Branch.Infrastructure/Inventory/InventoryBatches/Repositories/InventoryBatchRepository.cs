using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Domain.Inventory.InventoryBatches;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryBatches.Repositories;

/// <summary>
/// يفوّض عمليات دفعة المخزون للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InventoryBatchRepository(IBaseRepository<InventoryBatch> repository) : IInventoryBatchRepository
{
    public Task<InventoryBatch?> GetByIdAsync(Guid inventoryBatchId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(inventoryBatchId, cancellationToken);

    public void Add(InventoryBatch batch) => repository.Add(batch);
}
