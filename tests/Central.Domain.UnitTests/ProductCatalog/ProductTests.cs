using Central.Domain.ProductCatalog;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

public sealed class ProductTests
{
    [Fact]
    public void Create_PreservesSkuExactlyAsEntered()
    {
        var product = Product.Create("Ab-123", "Sample product", Guid.NewGuid());
        Assert.Equal("Ab-123", product.Sku);
    }

    [Theory]
    [InlineData(" AB-123 ")]
    [InlineData("AB 123")]
    [InlineData("AB\t123")]
    [InlineData("   ")]
    public void Create_WithWhitespaceInSku_Throws(string sku)
        => Assert.Throws<ArgumentException>(() => Product.Create(sku, "Sample product", Guid.NewGuid()));

    [Fact]
    public void Create_WithSkuLongerThan60Characters_Throws()
    {
        var sku = new string('A', 61);
        Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create(sku, "Sample product", Guid.NewGuid()));
    }

    [Fact]
    public void Create_WithNameLongerThan200Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            Product.Create("SKU-001", new string('A', 201), Guid.NewGuid()));

    [Fact]
    public void Create_WithDescriptionLongerThan2000Characters_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            Product.Create("SKU-001", "Sample product", Guid.NewGuid(), description: new string('A', 2001)));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Create_WithEmptyOptionalReferenceId_Throws(bool emptyBrandId, bool emptyCountryId)
    {
        var brandId = emptyBrandId ? Guid.Empty : (Guid?)null;
        var countryId = emptyCountryId ? Guid.Empty : (Guid?)null;

        Assert.Throws<ArgumentException>(() =>
            Product.Create("SKU-001", "Sample product", Guid.NewGuid(), brandId, countryId));
    }

    [Fact]
    public void Activate_WithoutInventoryBaseUnit_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, false, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(product.Activate);
    }

    [Fact]
    public void Activate_WithExactlyOneInventoryBaseUnit_Succeeds()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();
        Assert.Equal(ProductStatus.Active, product.Status);
    }

    [Fact]
    public void AddSecondInventoryBaseUnit_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(() =>
            product.AddUnit("BOX", "Box", ProductUnitKind.Package, true, true, false, false, 0));
    }

    [Fact]
    public void AddDuplicateUnitCode_IsCaseInsensitive_AndThrows()
    {
        var product = CreateProduct();
        product.AddUnit("ea", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        Assert.Throws<InvalidOperationException>(() =>
            product.AddUnit("EA", "Each copy", ProductUnitKind.Piece, false, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithCodeLongerThan30Characters_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            product.AddUnit(new string('A', 31), "Unit", ProductUnitKind.Piece, true, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithNameLongerThan80Characters_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            product.AddUnit("EA", new string('A', 81), ProductUnitKind.Piece, true, true, false, false, 0));
    }

    [Fact]
    public void AddUnit_WithPrecisionAboveThree_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            product.AddUnit("KG", "Kilogram", ProductUnitKind.Weight, true, true, false, true, 4));
    }

    [Fact]
    public void AddUnit_OpenPackOnNonPackageUnit_Throws()
    {
        var product = CreateProduct();
        Assert.Throws<ArgumentException>(() =>
            product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, true, false, 0));
    }

    [Theory]
    [InlineData(ProductUnitKind.Piece)]
    [InlineData(ProductUnitKind.Volume)]
    [InlineData(ProductUnitKind.Length)]
    [InlineData(ProductUnitKind.Package)]
    public void AddUnit_WeightBasedOnNonWeightUnit_Throws(ProductUnitKind kind)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(() =>
            product.AddUnit("UNIT", "Unit", kind, false, true, false, true, 2));
    }

    [Fact]
    public void AddUnit_WeightBasedOnWeightUnit_Succeeds()
    {
        var product = CreateProduct();

        product.AddUnit("KG", "Kilogram", ProductUnitKind.Weight, true, true, false, true, 3);

        Assert.True(Assert.Single(product.Units).IsWeightBased);
    }

    [Fact]
    public void DeactivateUnit_PreservesUnitButPreventsNewSales()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", "Box", ProductUnitKind.Package, false, true, false, false, 0);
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
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", "Box", ProductUnitKind.Package, false, true, false, false, 0);
        product.Activate();

        var baseUnit = product.Units.Single(x => x.IsInventoryBaseUnit);

        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(baseUnit.Id));
        Assert.True(baseUnit.IsActive);
    }

    [Fact]
    public void DeactivateUnit_WithUnknownUnitId_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();

        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(Guid.NewGuid()));
    }

    [Fact]
    public void DeactivateUnit_WithEmptyId_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.Activate();

        Assert.Throws<ArgumentException>(() => product.DeactivateUnit(Guid.Empty));
    }

    [Fact]
    public void DeactivateUnit_WhenAlreadyInactive_Throws()
    {
        var product = CreateProduct();
        product.AddUnit("EA", "Each", ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", "Box", ProductUnitKind.Package, false, true, false, false, 0);
        product.Activate();

        var unit = product.Units.Single(x => x.Code == "BOX");
        product.DeactivateUnit(unit.Id);

        Assert.Throws<InvalidOperationException>(() => product.DeactivateUnit(unit.Id));
    }

    [Fact]
    public void Create_WithDescription_PreservesTrimmedDescription()
    {
        var product = Product.Create("sku-002", "Sample product", Guid.NewGuid(), description: "  Product details  ");
        Assert.Equal("Product details", product.Description);
    }

    private static Product CreateProduct() => Product.Create("sku-001", "Sample product", Guid.NewGuid());
}
