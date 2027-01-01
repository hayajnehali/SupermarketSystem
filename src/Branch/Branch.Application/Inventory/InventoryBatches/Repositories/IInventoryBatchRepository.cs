using Branch.Domain.Inventory.InventoryBatches;

namespace Branch.Application.Inventory.InventoryBatches.Repositories;

/// <summary>Persistence contract for the InventoryBatch aggregate root.</summary>
public interface IInventoryBatchRepository
{
    Task<InventoryBatch?> GetByIdAsync(Guid inventoryBatchId, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryBatch>> GetByIdsAsync(IReadOnlyCollection<Guid> inventoryBatchIds, CancellationToken cancellationToken);

    /// <summary>The batches that came from these receipt lines, by receipt line.</summary>
    Task<IReadOnlyDictionary<Guid, InventoryBatch>> GetByReceiptLineIdsAsync(
        IReadOnlyCollection<Guid> receiptLineIds, CancellationToken cancellationToken);
    void Add(InventoryBatch batch);
}
