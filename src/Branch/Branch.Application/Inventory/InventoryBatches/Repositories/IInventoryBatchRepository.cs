using Branch.Domain.Inventory.InventoryBatches;

namespace Branch.Application.Inventory.InventoryBatches.Repositories;

/// <summary>Persistence contract for the InventoryBatch aggregate root.</summary>
public interface IInventoryBatchRepository
{
    Task<InventoryBatch?> GetByIdAsync(Guid inventoryBatchId, CancellationToken cancellationToken);
    void Add(InventoryBatch batch);
}
