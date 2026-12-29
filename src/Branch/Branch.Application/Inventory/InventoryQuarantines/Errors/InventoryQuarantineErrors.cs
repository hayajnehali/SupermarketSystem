using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.InventoryQuarantines.Errors;

/// <summary>
/// أخطاء عزل المخزون.
/// </summary>
public static class InventoryQuarantineErrors
{
    public static Error NotFound(Guid quarantineId) => Error.NotFound(
        "InventoryQuarantine.NotFound", $"Quarantine '{quarantineId}' does not exist.");
}
