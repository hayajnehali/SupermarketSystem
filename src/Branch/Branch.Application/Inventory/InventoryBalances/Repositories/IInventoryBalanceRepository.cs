using Branch.Domain.Inventory.InventoryBalances;

namespace Branch.Application.Inventory.InventoryBalances.Repositories;

/// <summary>Persistence contract for the InventoryBalance aggregate root.</summary>
public interface IInventoryBalanceRepository
{
    /// <summary>The balances of one batch in every location.</summary>
    Task<IReadOnlyList<InventoryBalance>> GetByBatchAsync(Guid inventoryBatchId, CancellationToken cancellationToken);

    /// <summary>The balances of several batches in every location.</summary>
    Task<IReadOnlyList<InventoryBalance>> GetByBatchesAsync(IReadOnlyCollection<Guid> inventoryBatchIds, CancellationToken cancellationToken);

    /// <summary>The balances of these products that still have a quantity, in every location.</summary>
    Task<IReadOnlyList<InventoryBalance>> GetOnHandByProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);
    Task<bool> AnyStockInAsync(IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken);
    void Add(InventoryBalance balance);
}
