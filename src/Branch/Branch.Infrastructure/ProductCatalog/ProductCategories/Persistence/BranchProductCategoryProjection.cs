namespace Branch.Infrastructure.ProductCatalog.ProductCategories.Persistence;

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
