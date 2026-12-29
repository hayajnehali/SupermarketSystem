namespace Branch.Application.Inventory;

/// <summary>The input limits of the inventory module; they keep every stored value and its product within the column precision.</summary>
internal static class InventoryLimits
{
    public const decimal MaxQuantity = 999_999_999.999m;
    public const decimal MaxUnitCost = 999_999_999m;
    public const int UnitCostDecimals = 6;
}
