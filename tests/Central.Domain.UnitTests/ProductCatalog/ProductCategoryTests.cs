using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات وحدة تتحقق من قواعد إنشاء تصنيف المنتجات، والحفاظ على القيم المدخلة، والتحقق من الرمز والاسم والوصف والترتيب وحالة التصنيف.
/// </summary>
public sealed class ProductCategoryTests
{
    private static LocalizedString L(string ar = "بقالة", string en = "Grocery") => new(ar, en);

    [Fact]
    public void Create_PreservesCodeAndLocalizedTextExactly()
    {
        var name = L("  بقالة  ", "  Grocery  ");
        var description = L("منتجات يومية", "Daily products");
        var category = ProductCategory.Create(null, "gRoCeRy", name, description, 2);
        Assert.Equal("gRoCeRy", category.CategoryCode);
        Assert.Same(name, category.Name);
        Assert.Equal("  بقالة  ", category.Name.Arabic);
        Assert.Equal("  Grocery  ", category.Name.English);
        Assert.Equal("منتجات يومية", category.Description!.Arabic);
        Assert.True(category.IsActive);
    }

    [Theory]
    [InlineData(" grocery")]
    [InlineData("grocery ")]
    [InlineData("  grocery  ")]
    public void Create_WithLeadingOrTrailingCodeWhitespace_Throws(string code)
        => Assert.Throws<ArgumentException>(() => ProductCategory.Create(null, code, L(), null, 0));

    [Fact]
    public void Create_WithCategoryCodeLongerThan50Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ProductCategory.Create(null, new string('A', 51), L(), null, 0));

    [Fact]
    public void Create_WithNameLanguageLongerThan150Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ProductCategory.Create(null, "FOOD", L(new string('أ', 151), "Food"), null, 0));

    [Fact]
    public void Create_WithDescriptionLanguageLongerThan500Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ProductCategory.Create(null, "FOOD", L(), L(new string('أ', 501), "Description"), 0));

    [Fact]
    public void Create_WithNegativeDisplayOrder_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ProductCategory.Create(null, "FOOD", L(), null, -1));

    [Fact]
    public void Create_WithEmptyParentId_Throws()
        => Assert.Throws<ArgumentException>(() => ProductCategory.Create(Guid.Empty, "FOOD", L(), null, 0));

    [Fact]
    public void UpdateDetails_WithNameLanguageLongerThan150Characters_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", L(), null, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => category.UpdateDetails(L(new string('أ', 151), "Food"), null, 0));
    }

    [Fact]
    public void UpdateDetails_WithDescriptionLanguageLongerThan500Characters_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", L(), null, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => category.UpdateDetails(L(), L(new string('أ', 501), "Description"), 0));
    }

    [Fact]
    public void UpdateDetails_OnInactiveCategory_Throws()
    {
        var category = ProductCategory.Create(null, "FOOD", L(), null, 0);
        category.Deactivate();
        Assert.Throws<InvalidOperationException>(() => category.UpdateDetails(L("مواد غذائية", "Groceries"), null, 1));
    }
}