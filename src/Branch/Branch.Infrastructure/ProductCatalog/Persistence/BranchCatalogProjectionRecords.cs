namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يحفظ نسخة فترة إتاحة المنتج الواردة من الكتالوج المركزي.
/// </summary>
public sealed class BranchProductAvailabilityProjection
{
    private BranchProductAvailabilityProjection() { }
    public Guid ProductBranchAvailabilityId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid BranchId { get; private set; }
    public byte AvailabilityStatus { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public Guid UpdatedByUserId { get; private set; }
}

/// <summary>
/// يحفظ نسخة قيمة خاصية المنتج المركزية في الفرع.
/// </summary>
public sealed class BranchProductAttributeProjection
{
    private BranchProductAttributeProjection() { }
    public Guid ProductAttributeId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductAttributeDefinitionId { get; private set; }
    public byte ValueType { get; private set; }
    public string? TextValueAr { get; private set; }
    public string? TextValueEn { get; private set; }
    public decimal? NumberValue { get; private set; }
    public bool? BooleanValue { get; private set; }
    public DateOnly? DateValue { get; private set; }
    public int DisplayOrder { get; private set; }
}

/// <summary>
/// يحفظ بيانات وسائط المنتج الواردة من الكتالوج المركزي في الفرع.
/// </summary>
public sealed class BranchProductMediaProjection
{
    private BranchProductMediaProjection() { }
    public Guid ProductMediaId { get; private set; }
    public Guid ProductId { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public byte MediaType { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public byte[] Sha256Hash { get; private set; } = [];
    public string? OriginalFileName { get; private set; }
    public string? AltTextAr { get; private set; }
    public string? AltTextEn { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// يحفظ نسخة تعريف خاصية المنتج المركزي في قاعدة الفرع.
/// </summary>
public sealed class BranchProductAttributeDefinitionProjection
{
    private BranchProductAttributeDefinitionProjection() { }
    public Guid ProductAttributeDefinitionId { get; private set; }
    public string AttributeCode { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string? DescriptionAr { get; private set; }
    public string? DescriptionEn { get; private set; }
    public byte ValueType { get; private set; }
    public string? UnitLabelAr { get; private set; }
    public string? UnitLabelEn { get; private set; }
    public Guid? ProductCategoryId { get; private set; }
    public bool IsSearchable { get; private set; }
    public bool IsVisibleOnStore { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// يحفظ نسخة باركود المنتج الواردة من الكتالوج المركزي.
/// </summary>
public sealed class BranchProductBarcodeProjection
{
    private BranchProductBarcodeProjection() { }
    public Guid ProductBarcodeId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? ProductUnitId { get; private set; }
    public string BarcodeValue { get; private set; } = string.Empty;
    public byte BarcodeType { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// يحفظ نسخة تحويل وحدتي المنتج المؤرخة.
/// </summary>
public sealed class BranchProductUnitConversionProjection
{
    private BranchProductUnitConversionProjection() { }
    public Guid ProductUnitConversionId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid FromProductUnitId { get; private set; }
    public Guid ToProductUnitId { get; private set; }
    public decimal ConversionFactor { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// يحفظ نسخة مكوّن المنتج المركب في قاعدة الفرع.
/// </summary>
public sealed class BranchCompositeProductComponentProjection
{
    private BranchCompositeProductComponentProjection() { }
    public Guid CompositeProductComponentId { get; private set; }
    public Guid CompositeProductId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public Guid ComponentProductUnitId { get; private set; }
    public decimal ComponentQuantity { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// سجل بنية تحتية لنسخة المنتج المركزية للقراءة فقط داخل قاعدة الفرع.
/// </summary>
public sealed class BranchProductProjection
{
    private BranchProductProjection() { }

    public Guid ProductId { get; private set; }
    public string SKU { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string? DescriptionAr { get; private set; }
    public string? DescriptionEn { get; private set; }
    public Guid ProductCategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? CountryOfOriginId { get; private set; }
    public byte ProductStatus { get; private set; }
    public bool RequiresExpiryTracking { get; private set; }
}

/// <summary>
/// سجل بنية تحتية لنسخة تصنيف المنتجات المركزية للقراءة فقط داخل قاعدة الفرع.
/// </summary>
public sealed class BranchProductCategoryProjection
{
    private BranchProductCategoryProjection() { }

    public Guid ProductCategoryId { get; private set; }
    public Guid? ParentCategoryId { get; private set; }
    public string CategoryCode { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string? DescriptionAr { get; private set; }
    public string? DescriptionEn { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// سجل بنية تحتية لنسخة وحدة المنتج المركزية للقراءة فقط داخل قاعدة الفرع.
/// </summary>
public sealed class BranchProductUnitProjection
{
    private BranchProductUnitProjection() { }

    public Guid ProductUnitId { get; private set; }
    public Guid ProductId { get; private set; }
    public string UnitCode { get; private set; } = string.Empty;
    public string UnitNameAr { get; private set; } = string.Empty;
    public string UnitNameEn { get; private set; } = string.Empty;
    public byte UnitKind { get; private set; }
    public bool IsInventoryBaseUnit { get; private set; }
    public bool IsSellable { get; private set; }
    public bool IsOpenPackAllowed { get; private set; }
    public bool IsWeightBased { get; private set; }
    public byte QuantityPrecision { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// سجل بنية تحتية لنسخة العلامة التجارية المركزية للقراءة فقط داخل قاعدة الفرع.
/// </summary>
public sealed class BranchBrandProjection
{
    private BranchBrandProjection() { }

    public Guid BrandId { get; private set; }
    public string BrandCode { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string? DescriptionAr { get; private set; }
    public string? DescriptionEn { get; private set; }
    public bool IsActive { get; private set; }
}

/// <summary>
/// سجل بنية تحتية لنسخة الدولة المركزية للقراءة فقط داخل قاعدة الفرع.
/// </summary>
public sealed class BranchCountryProjection
{
    private BranchCountryProjection() { }

    public Guid CountryId { get; private set; }
    public string CountryCode { get; private set; } = string.Empty;
    public string NameAr { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
}
