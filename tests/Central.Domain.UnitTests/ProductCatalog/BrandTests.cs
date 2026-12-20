using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات وحدة تتحقق من إنشاء العلامة التجارية والحفاظ على الرمز والاسم كما أُدخلا، ومن تطبيق حدود الطول وقواعد التعديل.
/// </summary>
public sealed class BrandTests
{
    private static LocalizedString L(string ar = "أكمي", string en = "Acme") => new(ar, en);

    [Fact]
    public void Create_PreservesCodeAndLocalizedNameExactly()
    {
        var name = L("  أكمي  ", "  Acme  ");
        var brand = Brand.Create("aCme", name);
        Assert.Equal("aCme", brand.BrandCode);
        Assert.Same(name, brand.Name);
        Assert.Equal("  أكمي  ", brand.Name.Arabic);
        Assert.Equal("  Acme  ", brand.Name.English);
        Assert.True(brand.IsActive);
    }

    [Fact]
    public void Create_WithLeadingOrTrailingCodeWhitespace_Throws()
        => Assert.Throws<ArgumentException>(() => Brand.Create(" ACME", L()));

    [Fact]
    public void Create_WithCodeLongerThan50Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Brand.Create(new string('A', 51), L()));

    [Fact]
    public void Create_WithNameLanguageLongerThan150Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Brand.Create("ACME", L(new string('أ', 151), "Acme")));

    [Fact]
    public void Create_PreservesOptionalLocalizedDescription()
    {
        var description = L("وصف العلامة", "Brand description");
        var brand = Brand.Create("ACME", L(), description);
        Assert.Same(description, brand.Description);
    }

    [Fact]
    public void Create_WithDescriptionLanguageLongerThan500Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Brand.Create("ACME", L(), L(new string('أ', 501), "Acme")));

    [Fact]
    public void UpdateDescription_OnInactiveBrand_Throws()
    {
        var brand = Brand.Create("ACME", L());
        brand.Deactivate();
        Assert.Throws<InvalidOperationException>(() => brand.UpdateDescription(L("وصف جديد", "New description")));
    }

    [Fact]
    public void UpdateName_OnInactiveBrand_Throws()
    {
        var brand = Brand.Create("ACME", L());
        brand.Deactivate();
        Assert.Throws<InvalidOperationException>(() => brand.UpdateName(L("مجموعة أكمي", "Acme Group")));
    }
}
