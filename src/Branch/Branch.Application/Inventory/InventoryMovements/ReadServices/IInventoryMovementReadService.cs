using Branch.Application.Inventory.InventoryMovements.DTOs;
using Branch.Application.Inventory.InventoryMovements.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.InventoryMovements.ReadServices;

/// <summary>Read-only queries on the stock ledger.</summary>
public interface IInventoryMovementReadService
{
    Task<Result<PagedResult<InventoryMovementSummaryResponse>>> SearchAsync(InventoryMovementFilter filter, CancellationToken cancellationToken);

    /// <param name="includeCosts">False leaves the unit costs empty.</param>
    Task<Result<InventoryMovementResponse>> GetAsync(Guid movementId, bool includeCosts, CancellationToken cancellationToken);
}
