using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Warehouses;

/// <summary>
/// يمثّل Aggregate المستودع في الفرع؛ يدير بيانات المستودع ومواقع التخزين التابعة له ويحافظ على حدود ملكية المواقع.
/// قواعد التفرد بين المستودعات تُفرض لاحقاً بفهارس قاعدة بيانات الفرع، ولا ينشئ هذا الكلاس أي اتصال بقاعدة بيانات أخرى.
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
            && _locations.All(x => x.Id != parentId))
        {
            throw new InvalidOperationException(
                "Parent location must already exist in the same warehouse.");
        }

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
            ?? throw new InvalidOperationException("Location does not belong to this warehouse.");

        location.Deactivate();
    }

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
            throw new InvalidOperationException("An inactive warehouse cannot be modified.");
    }
}
