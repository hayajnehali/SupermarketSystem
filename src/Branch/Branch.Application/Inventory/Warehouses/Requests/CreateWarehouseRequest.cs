namespace Branch.Application.Inventory.Warehouses.Requests;

/// <summary>A new warehouse of the branch; at most one active warehouse is the default.</summary>
public sealed record CreateWarehouseRequest(string Code, string Name, bool IsDefault = false);
