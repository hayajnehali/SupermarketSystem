using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.InventoryMovements.Errors;

/// <summary>
/// أخطاء حركات المخزون.
/// </summary>
public static class InventoryMovementErrors
{
    /// <summary>The same operation arrived twice, for example after a lost answer.</summary>
    public static readonly Error AlreadyRecorded = Error.Conflict(
        "InventoryMovement.AlreadyRecorded", "This operation is already recorded.");

    public static Error NotFound(Guid movementId) => Error.NotFound(
        "InventoryMovement.NotFound", $"Inventory movement '{movementId}' does not exist.");
}
