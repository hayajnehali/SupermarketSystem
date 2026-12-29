namespace Branch.Application.Inventory.OpeningStock.Requests;

/// <summary>A quantity with one cost and one expiry date in one location; it becomes its own batch.</summary>
public sealed record OpeningStockLineRequest(
    Guid WarehouseLocationId, decimal Quantity, decimal UnitCost, DateOnly? ExpiryDate = null, string? BatchCode = null);
