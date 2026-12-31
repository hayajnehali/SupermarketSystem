using Central.Domain.ProductCatalog.Enums;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.ProductAttributeDefinitions;

/// <summary>
/// تعريف مركزي قابل لإعادة الاستخدام لخاصية منتج ونطاق عرضها.
/// </summary>
public sealed class ProductAttributeDefinition : AggregateRoot
{
    private ProductAttributeDefinition() { }
    public string AttributeCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public LocalizedString? Description { get; private set; }
    public ProductAttributeValueType ValueType { get; private set; }
    public LocalizedString? UnitLabel { get; private set; }
    public Guid? ProductCategoryId { get; private set; }
    public bool IsSearchable { get; private set; }
    public bool IsVisibleOnStore { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static ProductAttributeDefinition Create(string code, LocalizedString name, ProductAttributeValueType valueType,
        Guid? categoryId = null, LocalizedString? description = null, LocalizedString? unitLabel = null,
        bool isSearchable = false, bool isVisibleOnStore = true, int displayOrder = 0)
    {
        EnsureRequiredText(code, 80, nameof(code)); ArgumentNullException.ThrowIfNull(name);
        if (name.Arabic.Length > 120 || name.English.Length > 120) throw new ArgumentOutOfRangeException(nameof(name));
        if (description is not null && (description.Arabic.Length > 500 || description.English.Length > 500)) throw new ArgumentOutOfRangeException(nameof(description));
        if (unitLabel is not null && (unitLabel.Arabic.Length > 40 || unitLabel.English.Length > 40)) throw new ArgumentOutOfRangeException(nameof(unitLabel));
        if (categoryId == Guid.Empty) throw new ArgumentException("Category identity cannot be empty when provided.", nameof(categoryId));
        if (!Enum.IsDefined(valueType)) throw new ArgumentOutOfRangeException(nameof(valueType));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        return new() { AttributeCode = code, Name = name, ValueType = valueType, ProductCategoryId = categoryId,
            Description = description, UnitLabel = unitLabel, IsSearchable = isSearchable,
            IsVisibleOnStore = isVisibleOnStore, DisplayOrder = displayOrder };
    }

    public void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Attribute definition is already inactive.");
        IsActive = false;
    }

    private static void EnsureRequiredText(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
