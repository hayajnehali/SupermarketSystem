using Branch.Application.Inventory.Warehouses.DTOs;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Warehouses.ReadServices;

/// <summary>Read-only queries on warehouses. A branch has only a few, so the list has no pages.</summary>
public interface IWarehouseReadService
{
    Task<Result<IReadOnlyList<WarehouseResponse>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<WarehouseResponse>> GetAsync(Guid warehouseId, CancellationToken cancellationToken);
}
