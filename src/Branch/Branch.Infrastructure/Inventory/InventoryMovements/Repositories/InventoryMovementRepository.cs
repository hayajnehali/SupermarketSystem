using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Domain.Inventory.InventoryMovements;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Inventory.InventoryMovements.Repositories;

/// <summary>
/// يفحص وجود الحركات ويفوّض إضافتها للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InventoryMovementRepository(IBaseRepository<InventoryMovement> repository) : IInventoryMovementRepository
{
    public Task<bool> OperationExistsAsync(Guid operationId, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.OperationId == operationId, cancellationToken);

    public Task<bool> AnyForProductAsync(Guid productId, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.Lines.Any(l => l.ProductId == productId), cancellationToken);

    public void Add(InventoryMovement movement) => repository.Add(movement);
}
