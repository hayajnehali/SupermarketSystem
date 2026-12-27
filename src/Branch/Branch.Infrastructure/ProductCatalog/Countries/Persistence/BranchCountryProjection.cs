namespace Branch.Infrastructure.ProductCatalog.Countries.Persistence;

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
