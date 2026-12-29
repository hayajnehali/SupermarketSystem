using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Warehouses.Errors;

/// <summary>
/// أخطاء المستودعات ومواقع التخزين.
/// </summary>
public static class WarehouseErrors
{
    public const string RuleViolation = "Warehouse.RuleViolation";

    public static readonly Error DefaultExists = Error.Conflict(
        "Warehouse.DefaultExists", "The branch already has a default warehouse.");

    public static readonly Error HasStock = Error.Conflict(
        "Warehouse.HasStock", "The warehouse or the location still holds stock.");

    public static Error NotFound(Guid warehouseId) => Error.NotFound(
        "Warehouse.NotFound", $"Warehouse '{warehouseId}' does not exist.");

    public static Error CodeInUse(string code) => Error.Conflict(
        "Warehouse.CodeInUse", $"Warehouse code '{code}' is already in use.", code);
}
