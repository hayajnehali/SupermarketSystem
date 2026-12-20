namespace Branch.Infrastructure.ProductCatalog.Persistence;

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
