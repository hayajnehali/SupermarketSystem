using Branch.Application.Inventory.InventoryQuarantines.DTOs;
using Branch.Application.Inventory.InventoryQuarantines.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.InventoryQuarantines.ReadServices;

/// <summary>Read-only queries on quarantined stock.</summary>
public interface IInventoryQuarantineReadService
{
    Task<Result<PagedResult<InventoryQuarantineResponse>>> SearchAsync(InventoryQuarantineFilter filter, CancellationToken cancellationToken);
    Task<Result<InventoryQuarantineResponse>> GetAsync(Guid quarantineId, CancellationToken cancellationToken);
}
