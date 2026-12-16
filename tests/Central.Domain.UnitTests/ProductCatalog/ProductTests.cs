using Central.Domain.ProductCatalog;
using Supermarket.Domain.Shared.ValueObjects;
using Xunit;

namespace Central.Domain.UnitTests.ProductCatalog;

/// <summary>
/// اختبارات وحدة تتحقق من قواعد Product Aggregate ووحداته، بما فيها SKU والحقول متعددة اللغات ووحدة المخزون الأساسية وإمكانية البيع والتعطيل.
/// </summary>
public sealed class ProductTests
{
    [Fact]
    public void BranchAvailability_IsOwnedByProductAndRejectsOverlappingPeriods()
    {
        var product = Product.Create("SKU-001", new LocalizedString("منتج", "Product"), Guid.NewGuid());
        var branchId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        product.ScheduleBranchAvailability(branchId, ProductBranchAvailabilityStatus.Permitted,
            start, start.AddDays(10), start, actorId);
        product.ScheduleBranchAvailability(branchId, ProductBranchAvailabilityStatus.NotPermitted,
            start.AddDays(10), null, start.AddDays(10), actorId);

        Assert.Equal(2, product.GetBranchAvailability().Count);
        Assert.Throws<InvalidOperationException>(() => product.ScheduleBranchAvailability(branchId,
            ProductBranchAvailabilityStatus.Permitted, start.AddDays(9), start.AddDays(11), start.AddDays(9), actorId));
        Assert.Throws<ArgumentOutOfRangeException>(() => product.ScheduleBranchAvailability(Guid.NewGuid(),
            ProductBranchAvailabilityStatus.Permitted, start, start, start, actorId));
    }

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

    [Fact]
    public void AddBarcode_TrimsOnlyOuterWhitespaceAndPreservesLeadingZeroes()
    {
        var product = CreateProduct();
        product.AddBarcode(" 04006381333931 ", ProductBarcodeType.Itf14, isPrimary: true);

        var barcode = Assert.Single(product.GetBarcodes());
        Assert.Equal("04006381333931", barcode.Value);
        Assert.True(barcode.IsPrimary);
    }

    [Theory]
    [InlineData("4006381333932", ProductBarcodeType.Ean13)]
    [InlineData("04252615", ProductBarcodeType.UpcE)]
    [InlineData("12345 678", ProductBarcodeType.Code128)]
    public void AddBarcode_WithInvalidSymbologyValue_Throws(string value, ProductBarcodeType type)
        => Assert.Throws<ArgumentException>(() => CreateProduct().AddBarcode(value, type));

    [Fact]
    public void AddBarcode_ValidatesUpcECheckDigit()
    {
        var product = CreateProduct();
        product.AddBarcode("04252614", ProductBarcodeType.UpcE);
        Assert.Equal("04252614", Assert.Single(product.GetBarcodes()).Value);
    }

    [Fact]
    public void AddBarcode_OnlyOneActivePrimaryAndUnitMustBelongToProduct()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        var unit = Assert.Single(product.Units);
        product.AddBarcode("4006381333931", ProductBarcodeType.Ean13, unit.Id, isPrimary: true);
        product.AddBarcode("96385074", ProductBarcodeType.Ean8, isPrimary: true);

        Assert.False(product.GetBarcodes().First(x => x.ProductUnitId == unit.Id).IsPrimary);
        Assert.True(product.GetBarcodes().Single(x => x.ProductUnitId is null).IsPrimary);
        Assert.Throws<InvalidOperationException>(() => product.AddBarcode("96385074", ProductBarcodeType.Ean8));
        Assert.Throws<InvalidOperationException>(() => product.AddBarcode("12345670", ProductBarcodeType.Ean8, Guid.NewGuid()));
    }

    [Fact]
    public void DeactivateBarcode_PreservesHistoryAndClearsPrimary()
    {
        var product = CreateProduct();
        product.AddBarcode("4006381333931", ProductBarcodeType.Ean13, isPrimary: true);
        var barcode = Assert.Single(product.GetBarcodes());

        var deactivatedAt = DateTime.UtcNow;
        product.DeactivateBarcode(barcode.Id, deactivatedAt);

        Assert.Contains(barcode, product.GetBarcodes());
        Assert.False(barcode.IsActive);
        Assert.False(barcode.IsPrimary);
        Assert.Equal(deactivatedAt, barcode.DeactivatedAtUtc);
    }

    [Fact]
    public void UnitConversion_UsesExplicitDirectionAndRejectsOverlappingPeriods()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
        var units = product.Units.ToArray();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        product.AddUnitConversion(units[1].Id, units[0].Id, 12m, start, start.AddMonths(1));

        Assert.Throws<InvalidOperationException>(() => product.AddUnitConversion(units[1].Id, units[0].Id,
            10m, start.AddDays(1)));
        product.AddUnitConversion(units[1].Id, units[0].Id, 10m, start.AddMonths(1));
        Assert.Equal(2, product.GetUnitConversions().Count);
        product.AddUnitConversion(units[0].Id, units[1].Id, 1m, start);
        Assert.Contains(product.GetUnitConversions(), conversion => conversion.FromProductUnitId == units[0].Id && conversion.ToProductUnitId == units[1].Id);
    }

    [Fact]
    public void EndUnitConversion_ClosesHistoryAndAllowsNewNonOverlappingVersion()
    {
        var product = CreateProduct();
        product.AddUnit("EA", L("حبة", "Each"), ProductUnitKind.Piece, true, true, false, false, 0);
        product.AddUnit("BOX", L("صندوق", "Box"), ProductUnitKind.Package, false, true, false, false, 0);
        var units = product.Units.ToArray();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        product.AddUnitConversion(units[1].Id, units[0].Id, 12m, start);
        var conversion = Assert.Single(product.GetUnitConversions());

        product.EndUnitConversion(conversion.Id, start.AddMonths(1));
        product.AddUnitConversion(units[1].Id, units[0].Id, 10m, start.AddMonths(1));

        Assert.False(conversion.IsActive);
        Assert.Equal(start.AddMonths(1), conversion.EffectiveToUtc);
        Assert.Equal(2, product.GetUnitConversions().Count);
    }

    [Fact]
    public void CompositeComponents_RequirePositiveQuantityDistinctProductAndNonOverlappingPeriods()
    {
        var product = CreateProduct();
        var componentId = Guid.NewGuid(); var unitId = Guid.NewGuid();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        product.AddCompositeComponent(componentId, unitId, 2.5m, start, start.AddMonths(1));

        Assert.Throws<InvalidOperationException>(() => product.AddCompositeComponent(componentId, unitId, 1m, start.AddDays(1)));
        Assert.Throws<InvalidOperationException>(() => product.AddCompositeComponent(product.Id, unitId, 1m, start.AddMonths(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => product.AddCompositeComponent(Guid.NewGuid(), Guid.NewGuid(), 0m, start));
    }

    [Fact]
    public void EndCompositeComponent_PreservesHistoryAndAllowsNextPeriod()
    {
        var product = CreateProduct();
        var componentId = Guid.NewGuid(); var unitId = Guid.NewGuid();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        product.AddCompositeComponent(componentId, unitId, 2m, start);
        var component = Assert.Single(product.GetComponents());

        product.EndCompositeComponent(component.Id, start.AddMonths(1));
        product.AddCompositeComponent(componentId, unitId, 3m, start.AddMonths(1));

        Assert.False(component.IsActive);
        Assert.Equal(2, product.GetComponents().Count);
    }

    [Fact]
    public void SetAttribute_ValidatesDefinitionTypeAndCategoryScopeAndUpdatesOwnedValue()
    {
        var product = CreateProduct();
        var definitionId = Guid.NewGuid(); var parentCategoryId = Guid.NewGuid();
        var categoryPath = new HashSet<Guid> { product.CategoryId, parentCategoryId };
        var value = ProductAttributeValue.FromText(L("أحمر", "Red"));

        product.SetAttribute(definitionId, ProductAttributeValueType.Text, parentCategoryId, categoryPath, value, 1);
        product.SetAttribute(definitionId, ProductAttributeValueType.Text, parentCategoryId, categoryPath,
            ProductAttributeValue.FromText(L("أحمر داكن", "Dark red")), 2);
        var attribute = Assert.Single(product.GetAttributes());
        Assert.Equal("Dark red", attribute.Value.Text!.English);
        Assert.Equal(2, attribute.DisplayOrder);
    }

    [Fact]
    public void SetAttribute_RejectsMismatchedTypeAndUnrelatedCategory()
    {
        var product = CreateProduct(); var definitionId = Guid.NewGuid();
        var text = ProductAttributeValue.FromText(L());
        Assert.Throws<ArgumentException>(() => product.SetAttribute(definitionId, ProductAttributeValueType.Number,
            null, new HashSet<Guid>(), text, 0));
        Assert.Throws<InvalidOperationException>(() => product.SetAttribute(definitionId, ProductAttributeValueType.Text,
            Guid.NewGuid(), new HashSet<Guid> { product.CategoryId }, text, 0));
    }

    [Fact]
    public void ProductAttributeValue_UsesOneTypedValueGroupAndValueEquality()
    {
        var first = ProductAttributeValue.FromText(L("أزرق", "Blue"));
        var second = ProductAttributeValue.FromText(L("أزرق", "Blue"));
        Assert.Equal(first, second);
        Assert.Equal(false, ProductAttributeValue.FromBoolean(false).Boolean);
        Assert.Equal(new DateOnly(2026, 1, 2), ProductAttributeValue.FromDate(new DateOnly(2026, 1, 2)).Date);
    }

    [Fact]
    public void ProductAttributeDefinition_ValidatesDisplayAndKeepsReusableScope()
    {
        var definition = ProductAttributeDefinition.Create("COLOR", L("اللون", "Color"), ProductAttributeValueType.Text,
            Guid.NewGuid(), unitLabel: L("لون", "Color"), isSearchable: true, displayOrder: 2);
        Assert.True(definition.IsSearchable);
        Assert.Equal(2, definition.DisplayOrder);
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductAttributeDefinition.Create("COLOR", L(), ProductAttributeValueType.Text, displayOrder: -1));
        definition.Deactivate();
        Assert.False(definition.IsActive);
    }

    [Fact]
    public void ProductMedia_RequiresValidMetadataAndMaintainsOnePrimaryActiveImage()
    {
        var product = CreateProduct();
        var hash = Enumerable.Range(0, 32).Select(x => (byte)x).ToArray();
        product.AddMedia("products/sku/image-1", ProductMediaType.Image, "image/jpeg", 2048, hash, "image.jpg", L("صورة", "Image"), 0, true);
        hash[0] = 255;
        product.AddMedia("products/sku/image-2", ProductMediaType.Image, "image/png", 1024, Enumerable.Repeat((byte)1, 32).ToArray(), null, null, 1, true);

        var first = product.GetMedia().First(); var second = product.GetMedia().Last();
        Assert.Equal((byte)0, first.Sha256Hash.Span[0]);
        Assert.False(first.IsPrimary);
        Assert.True(second.IsPrimary);
        Assert.Throws<ArgumentException>(() => product.AddMedia("bad", ProductMediaType.Image, "image/jpeg", 1, new byte[31], null, null, 0));
        var at = DateTime.UtcNow;
        product.DeactivateMedia(second.Id, at);
        Assert.False(second.IsActive);
        Assert.Equal(at, second.DeactivatedAtUtc);
    }

    private static Product CreateProduct() => Product.Create("sku-001", L(), Guid.NewGuid());
}
