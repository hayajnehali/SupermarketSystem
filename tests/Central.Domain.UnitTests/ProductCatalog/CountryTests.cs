using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

public sealed class CountryTests
{
    [Theory]
    [InlineData("jo", "JO")]
    [InlineData("US", "US")]
    public void Create_StoresUppercaseAlpha2Code(string code, string expected)
    {
        var country = Country.Create(code, "  Country  ");

        Assert.Equal(expected, country.CountryCode);
        Assert.Equal("Country", country.Name);
        Assert.True(country.IsActive);
    }

    [Theory]
    [InlineData("J")]
    [InlineData("JOR")]
    [InlineData("1O")]
    [InlineData("J!")]
    public void Create_WithInvalidAlpha2Code_Throws(string code)
        => Assert.Throws<ArgumentException>(() => Country.Create(code, "Country"));

    [Fact]
    public void Create_WithNameLongerThan100Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Country.Create("JO", new string('A', 101)));

    [Fact]
    public void UpdateName_OnInactiveCountry_Throws()
    {
        var country = Country.Create("JO", "Jordan");
        country.Deactivate();

        Assert.Throws<InvalidOperationException>(() => country.UpdateName("Hashemite Kingdom of Jordan"));
    }
}
