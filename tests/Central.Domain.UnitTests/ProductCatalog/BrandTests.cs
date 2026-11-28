using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

public sealed class BrandTests
{
    [Fact]
    public void Create_PreservesCodeAndTrimsName()
    {
        var brand = Brand.Create("aCme", "  Acme  ");

        Assert.Equal("aCme", brand.BrandCode);
        Assert.Equal("Acme", brand.Name);
        Assert.True(brand.IsActive);
    }

    [Fact]
    public void Create_WithLeadingOrTrailingCodeWhitespace_Throws()
        => Assert.Throws<ArgumentException>(() => Brand.Create(" ACME", "Acme"));

    [Fact]
    public void Create_WithCodeLongerThan50Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Brand.Create(new string('A', 51), "Acme"));

    [Fact]
    public void Create_WithNameLongerThan150Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Brand.Create("ACME", new string('A', 151)));

    [Fact]
    public void UpdateName_OnInactiveBrand_Throws()
    {
        var brand = Brand.Create("ACME", "Acme");
        brand.Deactivate();

        Assert.Throws<InvalidOperationException>(() => brand.UpdateName("Acme Group"));
    }
}
