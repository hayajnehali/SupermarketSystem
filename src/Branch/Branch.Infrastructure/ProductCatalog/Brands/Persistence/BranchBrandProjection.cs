namespace Branch.Infrastructure.ProductCatalog.Brands.Persistence;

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
