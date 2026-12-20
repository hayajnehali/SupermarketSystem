using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// أنواع القيم التي يقبلها تعريف خاصية المنتج.
/// </summary>
public enum ProductAttributeValueType : byte { Text = 1, Number = 2, Boolean = 3, Date = 4 }
/// <summary>
/// فئات وسائط المنتج المدعومة في الإصدار الأول.
/// </summary>
public enum ProductMediaType : byte { Image = 1 }

/// <summary>
/// قيمة خاصية غير ذات هوية تقارن بحسب قيمتها وتحمل نوعاً واحداً.
/// </summary>
public sealed record ProductAttributeValue
{
    private ProductAttributeValue() { }
    private ProductAttributeValue(ProductAttributeValueType type, LocalizedString? text, decimal? number, bool? boolean, DateOnly? date)
        => (Type, Text, Number, Boolean, Date) = (type, text, number, boolean, date);

    public ProductAttributeValueType Type { get; private init; }
    public LocalizedString? Text { get; private init; }
    public decimal? Number { get; private init; }
    public bool? Boolean { get; private init; }
    public DateOnly? Date { get; private init; }

    public static ProductAttributeValue FromText(LocalizedString value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Arabic.Length > 2000 || value.English.Length > 2000) throw new ArgumentOutOfRangeException(nameof(value));
        return new(ProductAttributeValueType.Text, value, null, null, null);
    }
    public static ProductAttributeValue FromNumber(decimal value)
    {
        if (decimal.Round(value, 6) != value) throw new ArgumentOutOfRangeException(nameof(value));
        return new(ProductAttributeValueType.Number, null, value, null, null);
    }
    public static ProductAttributeValue FromBoolean(bool value) => new(ProductAttributeValueType.Boolean, null, null, value, null);
    public static ProductAttributeValue FromDate(DateOnly value) => new(ProductAttributeValueType.Date, null, null, null, value);
}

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
        Required(code, 80, nameof(code)); ArgumentNullException.ThrowIfNull(name);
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

    private static void Required(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}

/// <summary>
/// قيمة خاصية مملوكة للمنتج ومرتبطة بتعريف مستقل.
/// </summary>
public sealed class ProductAttribute : EntityBase
{
    private ProductAttribute() { }
    public Guid ProductAttributeDefinitionId { get; private set; }
    public ProductAttributeValueType ValueType => Value.Type;
    public ProductAttributeValue Value { get; private set; } = null!;
    public int DisplayOrder { get; private set; }

    internal static ProductAttribute Create(Guid definitionId, ProductAttributeValue value, int displayOrder)
    {
        if (definitionId == Guid.Empty) throw new ArgumentException("Definition identity cannot be empty.", nameof(definitionId));
        ArgumentNullException.ThrowIfNull(value);
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        return new() { ProductAttributeDefinitionId = definitionId, Value = value, DisplayOrder = displayOrder };
    }
    internal void Update(ProductAttributeValue value, int displayOrder)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Type != ValueType) throw new ArgumentException("Attribute value type cannot change for an existing product value.", nameof(value));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        Value = value; DisplayOrder = displayOrder;
    }
}

/// <summary>
/// بيانات وسائط مملوكة للمنتج تحفظ مرجع التخزين وبصمة المحتوى.
/// </summary>
public sealed class ProductMedia : EntityBase
{
    private byte[] _sha256Hash = [];
    private ProductMedia() { }
    public string StorageKey { get; private set; } = string.Empty;
    public ProductMediaType MediaType { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public ReadOnlyMemory<byte> Sha256Hash => _sha256Hash;
    public string? OriginalFileName { get; private set; }
    public LocalizedString? AltText { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime? DeactivatedAtUtc { get; private set; }

    internal static ProductMedia Create(string storageKey, ProductMediaType mediaType, string contentType, long sizeBytes,
        ReadOnlySpan<byte> sha256Hash, string? originalFileName, LocalizedString? altText, int displayOrder, bool isPrimary)
    {
        Required(storageKey, 500, nameof(storageKey)); Required(contentType, 100, nameof(contentType));
        if (!Enum.IsDefined(mediaType)) throw new ArgumentOutOfRangeException(nameof(mediaType));
        if (sizeBytes <= 0) throw new ArgumentOutOfRangeException(nameof(sizeBytes));
        if (sha256Hash.Length != 32) throw new ArgumentException("SHA-256 hash must contain exactly 32 bytes.", nameof(sha256Hash));
        if (originalFileName?.Length > 255) throw new ArgumentOutOfRangeException(nameof(originalFileName));
        if (altText is not null && (altText.Arabic.Length > 300 || altText.English.Length > 300)) throw new ArgumentOutOfRangeException(nameof(altText));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        return new() { StorageKey = storageKey, MediaType = mediaType, ContentType = contentType, SizeBytes = sizeBytes,
            _sha256Hash = sha256Hash.ToArray(), OriginalFileName = originalFileName, AltText = altText,
            DisplayOrder = displayOrder, IsPrimary = isPrimary };
    }
    internal void ClearPrimary() => IsPrimary = false;
    internal void Deactivate(DateTime atUtc)
    {
        if (!IsActive) throw new InvalidOperationException("Product media is already inactive.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        IsActive = false; IsPrimary = false; DeactivatedAtUtc = atUtc;
    }
    private static void Required(string value, int max, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}
