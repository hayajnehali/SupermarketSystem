using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Inventory.Warehouses;

/// <summary>
/// يمثّل Aggregate المستودع في الفرع؛ يدير بيانات المستودع ومواقع التخزين التابعة له ويحافظ على حدود ملكية المواقع.
/// قواعد التفرد بين المستودعات تفرضها فهارس قاعدة بيانات الفرع، ولا ينشئ هذا الكلاس أي اتصال بقاعدة بيانات أخرى.
/// </summary>
public sealed class Warehouse : AggregateRoot
{
    private readonly List<WarehouseLocation> _locations = [];

    private Warehouse()
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<WarehouseLocation> Locations => _locations.AsReadOnly();

    public static Warehouse Create(string code, string name, bool isDefault = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        if (code.Length > 30)
            throw new ArgumentOutOfRangeException(nameof(code), "Warehouse code cannot exceed 30 characters.");

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > 120)
            throw new ArgumentOutOfRangeException(nameof(name), "Warehouse name cannot exceed 120 characters.");

        return new Warehouse
        {
            Code = code,
            Name = name,
            IsDefault = isDefault
        };
    }

    /// <summary>
    /// يضيف موقع تخزين جديداً، ويتأكد من أن الموقع الأب -إن وجد- تابع للمستودع نفسه.
    /// </summary>
    public Guid AddLocation(
        string code,
        string name,
        WarehouseLocationType type,
        bool isSellableLocation,
        Guid? parentLocationId = null)
    {
        EnsureActive();

        if (parentLocationId is { } parentId
            && _locations.All(x => x.Id != parentId || !x.IsActive))
        {
            throw new RuleViolationException("Warehouse.ParentLocationNotFound",
                "Parent location must already exist and be active in the same warehouse.");
        }

        if (_locations.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
            throw new RuleViolationException("Warehouse.LocationCodeExists", "The location code already exists in this warehouse.", code);

        var location = WarehouseLocation.Create(
            Id,
            parentLocationId,
            code,
            name,
            type,
            isSellableLocation);

        _locations.Add(location);
        return location.Id;
    }

    /// <summary>
    /// يعطّل موقع التخزين دون حذفه، حفاظاً على المراجع التاريخية وحركات المخزون السابقة.
    /// </summary>
    public void DeactivateLocation(Guid locationId)
    {
        EnsureActive();

        if (locationId == Guid.Empty)
            throw new ArgumentException("Location ID cannot be empty.", nameof(locationId));

        var location = _locations.SingleOrDefault(x => x.Id == locationId)
            ?? throw new RuleViolationException("Warehouse.LocationNotFound", "Location does not belong to this warehouse.");

        location.Deactivate();
    }

    /// <summary>The location, when it can take stock; null when it is missing or it or the warehouse is inactive.</summary>
    public WarehouseLocation? FindActiveLocation(Guid locationId)
        => IsActive ? _locations.SingleOrDefault(x => x.Id == locationId && x.IsActive) : null;

    /// <summary>
    /// يعطّل المستودع دون حذف بياناته أو مواقعه التاريخية.
    /// </summary>
    public void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new RuleViolationException("Warehouse.Inactive", "An inactive warehouse cannot be modified.");
    }
}
