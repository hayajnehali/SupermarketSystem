namespace Branch.Application.Inventory.Warehouses.DTOs;

/// <summary>مستودع في الفرع مع مواقعه.</summary>
public sealed record WarehouseResponse(
    Guid Id, string Code, string Name, bool IsDefault, bool IsActive, IReadOnlyList<WarehouseLocationResponse> Locations);
