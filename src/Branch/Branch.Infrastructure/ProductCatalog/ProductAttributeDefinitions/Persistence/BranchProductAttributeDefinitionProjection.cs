namespace Branch.Infrastructure.ProductCatalog.ProductAttributeDefinitions.Persistence;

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
