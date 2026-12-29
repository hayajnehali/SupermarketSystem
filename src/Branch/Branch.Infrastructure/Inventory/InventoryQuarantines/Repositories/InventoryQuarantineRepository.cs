using Branch.Application.Inventory.InventoryQuarantines.Repositories;
using Branch.Domain.Inventory.InventoryQuarantines;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryQuarantines.Repositories;

/// <summary>
/// يفوّض عمليات سجل العزل للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InventoryQuarantineRepository(IBaseRepository<InventoryQuarantine> repository) : IInventoryQuarantineRepository
{
    public Task<InventoryQuarantine?> GetByIdAsync(Guid quarantineId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(quarantineId, cancellationToken);

    public void Add(InventoryQuarantine quarantine) => repository.Add(quarantine);
}
