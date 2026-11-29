using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Warehouses;

/// <summary>
/// يمثّل موقع تخزين تابعاً لمستودع؛ يحتفظ بعلاقته الهرمية الاختيارية وبنوع الموقع وقابليته لاحتواء مخزون قابل للبيع.
/// لا يملك مستودعاً مستقلاً، بل تتم إدارته حصراً من خلال Warehouse.
/// </summary>
public sealed class WarehouseLocation : EntityBase
{
    private WarehouseLocation()
    {
    }

    public Guid WarehouseId { get; private set; }
    public Guid? ParentLocationId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public WarehouseLocationType Type { get; private set; }
    public bool IsSellableLocation { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static WarehouseLocation Create(
        Guid warehouseId,
        Guid? parentLocationId,
        string code,
        string name,
        WarehouseLocationType type,
        bool isSellableLocation)
    {
        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse ID cannot be empty.", nameof(warehouseId));

        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (code.Length > 40)
            throw new ArgumentOutOfRangeException(nameof(code), "Location code cannot exceed 40 characters.");

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > 120)
            throw new ArgumentOutOfRangeException(nameof(name), "Location name cannot exceed 120 characters.");

        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), "Unsupported warehouse location type.");

        if (parentLocationId == Guid.Empty)
            throw new ArgumentException("Parent location ID cannot be empty when provided.", nameof(parentLocationId));

        return new WarehouseLocation
        {
            WarehouseId = warehouseId,
            ParentLocationId = parentLocationId,
            Code = code,
            Name = name,
            Type = type,
            IsSellableLocation = isSellableLocation
        };
    }

    internal void Deactivate()
    {
        IsActive = false;
    }
}
