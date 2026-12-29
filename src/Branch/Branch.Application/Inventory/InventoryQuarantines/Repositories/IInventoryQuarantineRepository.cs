using Branch.Domain.Inventory.InventoryQuarantines;

namespace Branch.Application.Inventory.InventoryQuarantines.Repositories;

/// <summary>Persistence contract for the InventoryQuarantine aggregate root.</summary>
public interface IInventoryQuarantineRepository
{
    Task<InventoryQuarantine?> GetByIdAsync(Guid quarantineId, CancellationToken cancellationToken);
    void Add(InventoryQuarantine quarantine);
}
