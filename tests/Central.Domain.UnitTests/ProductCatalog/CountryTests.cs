using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات وحدة تتحقق من صحة رمز الدولة وتحويله إلى الصيغة القياسية، ومن التحقق من الاسم وسلوك تعطيل الدولة.
/// </summary>
public sealed class CountryTests
{
    private static LocalizedString L(string ar = "الأردن", string en = "Jordan") => new(ar, en);

    [Theory]
    [InlineData("jo", "JO")]
    [InlineData("US", "US")]
    public void Create_StoresUppercaseAlpha2Code(string code, string expected)
    {
        var name = L("  الأردن  ", "  Jordan  ");
        var country = Country.Create(code, name);
        Assert.Equal(expected, country.CountryCode);
        Assert.Same(name, country.Name);
        Assert.Equal("  الأردن  ", country.Name.Arabic);
        Assert.True(country.IsActive);
    }

    [Theory]
    [InlineData("J")]
    [InlineData("JOR")]
    [InlineData("1O")]
    [InlineData("J!")]
    public void Create_WithInvalidAlpha2Code_Throws(string code)
        => Assert.Throws<ArgumentException>(() => Country.Create(code, L()));

    [Fact]
    public void Create_WithNameLanguageLongerThan100Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Country.Create("JO", L(new string('أ', 101), "Jordan")));

    [Fact]
    public void UpdateName_OnInactiveCountry_Throws()
    {
        var country = Country.Create("JO", L());
        country.Deactivate();
        Assert.Throws<InvalidOperationException>(() => country.UpdateName(L("المملكة الأردنية الهاشمية", "Hashemite Kingdom of Jordan")));
    }
}