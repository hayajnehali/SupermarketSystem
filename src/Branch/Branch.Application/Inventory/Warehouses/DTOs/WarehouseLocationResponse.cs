using Branch.Domain.Inventory.Warehouses;

namespace Branch.Application.Inventory.Warehouses.DTOs;

/// <summary>موقع تخزين داخل المستودع.</summary>
public sealed record WarehouseLocationResponse(
    Guid Id, string Code, string Name, WarehouseLocationType Type, bool IsSellableLocation, Guid? ParentLocationId, bool IsActive);
