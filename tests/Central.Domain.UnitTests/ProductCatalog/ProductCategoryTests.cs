using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

public sealed class ProductCategoryTests
{
    [Fact]
    public void Create_PreservesCodeExactlyAndTrimsOtherText()
    {
        var category = ProductCategory.Create(null, "gRoCeRy", "  Grocery  ", "  Daily products  ", 2);
        Assert.Equal("gRoCeRy", category.CategoryCode);
        Assert.Equal("Grocery", category.Name);
        Assert.Equal("Daily products", category.Description);
        Assert.True(category.IsActive);
    }

    [Theory]
    [InlineData(" grocery")]
    [InlineData("grocery ")]
    [InlineData("  grocery  ")]
    public void Create_WithLeadingOrTrailingCodeWhitespace_Throws(string categoryCode)
        => Assert.Throws<ArgumentException>(() => ProductCategory.Create(null, categoryCode, "Grocery", null, 0));

    [Fact]
    public void Create_WithCategoryCodeLongerThan50Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductCategory.Create(null, new string('A', 51), "Grocery", null, 0));

    [Fact]
    public void Create_WithNameLongerThan150Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductCategory.Create(null, "FOOD", new string('A', 151), null, 0));

    [Fact]
    public void Create_WithDescriptionLongerThan500Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductCategory.Create(null, "FOOD", "Food", new string('A', 501), 0));

    [Fact]
    public void Create_WithNegativeDisplayOrder_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ProductCategory.Create(null, "FOOD", "Food", null, -1));

    [Fact]
    public void Create_WithEmptyParentId_Throws()
        => Assert.Throws<ArgumentException>(() => ProductCategory.Create(Guid.Empty, "FOOD", "Food", null, 0));

    [Fact]
    public void UpdateDetails_WithNameLongerThan150Characters_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", "Food", null, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => category.UpdateDetails(new string('A', 151), null, 0));
    }

    [Fact]
    public void UpdateDetails_WithDescriptionLongerThan500Characters_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", "Food", null, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => category.UpdateDetails("Food", new string('A', 501), 0));
    }

    [Fact]
    public void UpdateDetails_OnInactiveCategory_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", "Food", null, 0);
        category.Deactivate();
        Assert.Throws<InvalidOperationException>(() => category.UpdateDetails("Groceries", null, 1));
    }
}
