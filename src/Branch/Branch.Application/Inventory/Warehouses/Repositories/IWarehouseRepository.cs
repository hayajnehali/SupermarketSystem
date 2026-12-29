using Branch.Domain.Inventory.Warehouses;

namespace Branch.Application.Inventory.Warehouses.Repositories;

/// <summary>Persistence contract for the Warehouse aggregate root; warehouses are loaded with their locations.</summary>
public interface IWarehouseRepository
{
    Task<Warehouse?> GetByIdAsync(Guid warehouseId, CancellationToken cancellationToken);

    /// <summary>The warehouses that own these locations.</summary>
    Task<IReadOnlyList<Warehouse>> GetByLocationIdsAsync(IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken);

    /// <summary>Whether the code is taken, and whether an active default warehouse exists.</summary>
    Task<(bool CodeExists, bool DefaultExists)> CheckNewWarehouseAsync(string code, CancellationToken cancellationToken);
    void Add(Warehouse warehouse);
}
