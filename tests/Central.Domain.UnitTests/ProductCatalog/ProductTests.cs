using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات وحدة تتحقق من قواعد Product Aggregate ووحداته، بما فيها SKU والحقول متعددة اللغات ووحدة المخزون الأساسية وإمكانية البيع والتعطيل.
/// </summary>
public sealed class ProductTests
{
    private static LocalizedString L(string ar = "منتج", string en = "Product") => new(ar, en);

    [Fact]
    public void Create_PreservesSkuAndLocalizedTextExactly()
    {
        var name = L("  منتج  ", "  Product  ");
        var product = Product.Create("Ab-123", name, Guid.NewGuid(), description: L("وصف", "Description"));
        Assert.Equal("Ab-123", product.Sku);
        Assert.Same(name, product.Name);
        Assert.Equal("  منتج  ", product.Name.Arabic);
        Assert.Equal("  Product  ", product.Name.English);
        Assert.Equal("وصف", product.Description!.Arabic);
    }

    [Theory]
    [InlineData(" AB-123 ")]
    [InlineData("AB 123")]
    [InlineData("AB\t123")]
    [InlineData("   ")]
    public void Create_WithWhitespaceInSku_Throws(string sku)
        => Assert.Throws<ArgumentException>(() => Product.Create(sku, L(), Guid.NewGuid()));

    [Fact]
    public void Create_WithSkuLongerThan60Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create(new string('A', 61), L(), Guid.NewGuid()));

    [Fact]
    public void Create_WithNameLanguageLongerThan200Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create("SKU-001", L(new string('أ', 201), "Product"), Guid.NewGuid()));

    [Fact]
    public void Create_WithDescriptionLanguageLongerThan2000Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create("SKU-001", L(), Guid.NewGuid(), description: L(new string('أ', 2001), "Description")));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Create_WithEmptyOptionalReferenceId_Throws(bool emptyBrandId, bool emptyCountryId)
    {
        var brandId = emptyBrandId ? Guid.Empty : (Guid?)null;
        var countryId = emptyCountryId ? Guid.Empty : (Guid?)null;
        Assert.Throws<ArgumentException>(() => Product.Create("SKU-001", L(), Guid.NewGuid(), brandId, countryId));
    }

    [Fact]
    public void Activate_WithoutInventoryBaseUnit_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, false, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(product.Activate);
    }

    [Fact]
    public void Activate_WithExactlyOneInventoryBaseUnit_Succeeds()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();
        Assert.Equal(ProductStatus.Active, product.Status);
    }

    [Fact]
    public void AddSecondInventoryBaseUnit_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(() => product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, true, true, false, false, 0));
    }

    [Fact]
    public void AddDuplicateUnitCode_IsCaseInsensitive_AndThrows()
    {
        var product = CreateProduct();
        product.AddUnit("ea", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(() => product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, false, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithCodeLongerThan30Characters_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() => product.AddUnit(new string('A', 31), L(), ProductUnitKind.Piece, true, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithNameLanguageLongerThan80Characters_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() => product.AddUnit("EA", L(new string('أ', 81), "Each"), ProductUnitKind.Piece, true, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithPrecisionAboveThree_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() => product.AddUnit("KG", L("كيلوغرام", "Kilogram"), ProductUnitKind.Weight, true, true, false, true, 4));
    }

    [Fact]
    public void AddUnit_OpenPackOnNonPackageUnit_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentException>(() => product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, true, false, 0));
    }

    [Theory]
    [InlineData(ProductUnitKind.Piece)]
    [InlineData(ProductUnitKind.Volume)]
    [InlineData(ProductUnitKind.Length)]
    [InlineData(ProductUnitKind.Package)]
    public void AddUnit_WeightBasedOnNonWeightUnit_Throws(ProductUnitKind kind)
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentException>(() => product.AddUnit("UNIT", L(), kind, false, true, false, true, 2));
    }

    [Fact]
    public void AddUnit_WeightBasedOnWeightUnit_Succeeds()
    {
        var product = CreateProduct();
        product.AddUnit("KG", L("كيلوغرام", "Kilogram"), ProductUnitKind.Weight, true, true, false, true, 3);
        Assert.True(Assert.Single(product.Units).IsWeightBased);
    }

    [Fact]
    public void DeactivateUnit_PreservesUnitButPreventsNewSales()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
        product.Activate();
        var unit = product.Units.Single(x => x.Code == "BOX");
        product.DeactivateUnit(unit.Id);
        Assert.Contains(unit, product.Units);
        Assert.False(unit.IsActive);
        Assert.False(unit.CanBeSold);
    }

    [Fact]
    public void DeactivateUnit_OnInventoryBaseUnit_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
        product.Activate();
        var baseUnit = product.Units.Single(x => x.IsInventoryBaseUnit);
        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(baseUnit.Id));
        Assert.True(baseUnit.IsActive);
    }

    [Fact]
    public void DeactivateUnit_WithUnknownUnitId_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();
        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(Guid.NewGuid()));
    }

    [Fact]
    public void DeactivateUnit_WithEmptyId_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();
        Assert.Throws<ArgumentException>(() => product.DeactivateUnit(Guid.Empty));
    }

    [Fact]
    public void DeactivateUnit_WhenAlreadyInactive_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
        product.Activate();
        var unit = product.Units.Single(x => x.Code == "BOX");
        product.DeactivateUnit(unit.Id);
        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(unit.Id));
    }

    private static Product CreateProduct() => Product.Create("sku-001", L(), Guid.NewGuid());
}