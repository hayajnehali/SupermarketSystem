using Branch.Domain.Inventory.InventoryMovements;

namespace Branch.Application.Inventory.InventoryMovements.Repositories;

/// <summary>Persistence contract for the InventoryMovement aggregate root; a movement is never changed or removed.</summary>
public interface IInventoryMovementRepository
{
    Task<bool> OperationExistsAsync(Guid operationId, CancellationToken cancellationToken);
    Task<bool> AnyForProductAsync(Guid productId, CancellationToken cancellationToken);
    void Add(InventoryMovement movement);
}
