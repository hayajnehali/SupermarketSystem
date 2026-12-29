using Branch.Domain.Inventory.Warehouses;

namespace Branch.Application.Inventory.Warehouses.Requests;

/// <summary>A new storage location, such as the sales floor or a refrigerator.</summary>
public sealed record WarehouseLocationRequest(
    string Code, string Name, WarehouseLocationType Type, bool IsSellableLocation, Guid? ParentLocationId = null);
