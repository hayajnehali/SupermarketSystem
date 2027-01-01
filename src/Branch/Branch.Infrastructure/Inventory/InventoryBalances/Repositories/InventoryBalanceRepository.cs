using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Domain.Inventory.InventoryBalances;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryBalances.Repositories;

/// <summary>
/// يحمّل أرصدة الدفعة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InventoryBalanceRepository(IBaseRepository<InventoryBalance> repository) : IInventoryBalanceRepository
{
    public async Task<IReadOnlyList<InventoryBalance>> GetByBatchAsync(Guid inventoryBatchId, CancellationToken cancellationToken)
        => await repository.Query().Where(x => x.InventoryBatchId == inventoryBatchId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryBalance>> GetByBatchesAsync(
        IReadOnlyCollection<Guid> inventoryBatchIds, CancellationToken cancellationToken)
        => await repository.Query().Where(x => inventoryBatchIds.Contains(x.InventoryBatchId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryBalance>> GetOnHandByProductsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
        => await repository.Query().Where(x => productIds.Contains(x.ProductId) && x.OnHandQuantity > 0).ToListAsync(cancellationToken);

    public Task<bool> AnyStockInAsync(IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => locationIds.Contains(x.WarehouseLocationId) && x.OnHandQuantity > 0, cancellationToken);

    public void Add(InventoryBalance balance) => repository.Add(balance);
}
