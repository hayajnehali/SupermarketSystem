using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Domain.ProductCatalog.BranchProducts;

/// <summary>
/// وحدة منتج في نسخة الفرع؛ الوحدة الموقوفة تبقى لأن الأرصدة والحركات تشير إليها.
/// </summary>
public sealed class BranchProductUnit : EntityBase
{
    private BranchProductUnit() { }
    public Guid BranchProductId { get; private set; }
    /// <summary>The identity of the unit in Central.</summary>
    public Guid ProductUnitId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public bool IsInventoryBaseUnit { get; private set; }
    public bool IsSellable { get; private set; }
    public bool IsOpenPackAllowed { get; private set; }
    public bool IsWeightBased { get; private set; }
    public byte QuantityPrecision { get; private set; }
    public bool IsActive { get; private set; }

    internal static BranchProductUnit Create(Guid branchProductId, BranchProductUnitDetails details)
    {
        var unit = new BranchProductUnit { BranchProductId = branchProductId, ProductUnitId = details.ProductUnitId };
        unit.Update(details);
        return unit;
    }

    internal void Update(BranchProductUnitDetails details)
    {
        Code = details.Code; Name = details.Name; IsInventoryBaseUnit = details.IsInventoryBaseUnit; IsSellable = details.IsSellable;
        IsOpenPackAllowed = details.IsOpenPackAllowed; IsWeightBased = details.IsWeightBased;
        QuantityPrecision = details.QuantityPrecision; IsActive = details.IsActive;
    }
}

/// <summary>
/// باركود المنتج أو إحدى وحداته في نسخة الفرع؛ يُقرأ به المنتج ما دام فعّالاً.
/// </summary>
public sealed class BranchProductBarcode : EntityBase
{
    private BranchProductBarcode() { }
    public Guid BranchProductId { get; private set; }
    /// <summary>The identity of the barcode in Central.</summary>
    public Guid ProductBarcodeId { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public Guid? ProductUnitId { get; private set; }
    public bool IsActive { get; private set; }

    internal static BranchProductBarcode Create(Guid branchProductId, BranchProductBarcodeDetails details)
    {
        var barcode = new BranchProductBarcode { BranchProductId = branchProductId, ProductBarcodeId = details.ProductBarcodeId };
        barcode.Update(details);
        return barcode;
    }

    internal void Update(BranchProductBarcodeDetails details)
    {
        Value = details.Value; ProductUnitId = details.ProductUnitId; IsActive = details.IsActive;
    }
}

/// <summary>
/// تحويل بين وحدتين خلال فترة، مثل صندوق فيه 12 قطعة؛ تبقى الفترات السابقة لأن الكميات القديمة حُسبت بها.
/// </summary>
public sealed class BranchProductUnitConversion : EntityBase
{
    private BranchProductUnitConversion() { }
    public Guid BranchProductId { get; private set; }
    /// <summary>The identity of the conversion in Central.</summary>
    public Guid ProductUnitConversionId { get; private set; }
    public Guid FromProductUnitId { get; private set; }
    public Guid ToProductUnitId { get; private set; }
    public decimal ConversionFactor { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }

    internal static BranchProductUnitConversion Create(Guid branchProductId, BranchProductUnitConversionDetails details)
    {
        var conversion = new BranchProductUnitConversion { BranchProductId = branchProductId, ProductUnitConversionId = details.ProductUnitConversionId };
        conversion.Update(details);
        return conversion;
    }

    internal void Update(BranchProductUnitConversionDetails details)
    {
        FromProductUnitId = details.FromProductUnitId; ToProductUnitId = details.ToProductUnitId; ConversionFactor = details.ConversionFactor;
        EffectiveFromUtc = details.EffectiveFromUtc; EffectiveToUtc = details.EffectiveToUtc;
    }
}

/// <summary>
/// جذر نسخة الفرع من منتج مركزي؛ للقراءة فقط في الفرع، ولا يتغير إلا بما يصل من المركز (TD-04 وTD-61).
/// </summary>
public sealed class BranchProduct : AggregateRoot
{
    private readonly List<BranchProductUnit> _units = [];
    private readonly List<BranchProductBarcode> _barcodes = [];
    private readonly List<BranchProductUnitConversion> _unitConversions = [];
    private BranchProduct() { }

    /// <summary>The identity of the product in Central; stock and orders refer to it.</summary>
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public bool RequiresExpiryTracking { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<BranchProductUnit> Units => _units.AsReadOnly();
    public IReadOnlyCollection<BranchProductBarcode> Barcodes => _barcodes.AsReadOnly();
    public IReadOnlyCollection<BranchProductUnitConversion> UnitConversions => _unitConversions.AsReadOnly();

    public static BranchProduct CreateFromCentral(Guid productId, BranchProductDetails details)
    {
        EnsureIdentity(productId, nameof(productId));
        var product = new BranchProduct { ProductId = productId };
        product.Update(details);
        return product;
    }

    /// <summary>
    /// Takes over the current state in Central. Receiving the same state again changes nothing. Children are updated in
    /// place and never removed, because Central does not remove them either. Invalid details change nothing.
    /// </summary>
    public void Update(BranchProductDetails details)
    {
        EnsureValidDetails(details);

        Sku = details.Sku; Name = details.Name; RequiresExpiryTracking = details.RequiresExpiryTracking; IsActive = details.IsActive;
        foreach (var unit in details.Units)
            if (_units.SingleOrDefault(x => x.ProductUnitId == unit.ProductUnitId) is { } known) known.Update(unit);
            else _units.Add(BranchProductUnit.Create(Id, unit));
        foreach (var barcode in details.Barcodes)
            if (_barcodes.SingleOrDefault(x => x.ProductBarcodeId == barcode.ProductBarcodeId) is { } known) known.Update(barcode);
            else _barcodes.Add(BranchProductBarcode.Create(Id, barcode));
        foreach (var conversion in details.UnitConversions)
            if (_unitConversions.SingleOrDefault(x => x.ProductUnitConversionId == conversion.ProductUnitConversionId) is { } known) known.Update(conversion);
            else _unitConversions.Add(BranchProductUnitConversion.Create(Id, conversion));
    }

    /// <summary>How many inventory base units one of these units holds at a time; null when no conversion applies.</summary>
    public decimal? GetFactorToBaseUnit(Guid productUnitId, DateTime atUtc)
    {
        var baseUnitId = _units.Single(x => x.IsInventoryBaseUnit).ProductUnitId;
        return productUnitId == baseUnitId ? 1m : _unitConversions
            .Where(x => x.FromProductUnitId == productUnitId && x.ToProductUnitId == baseUnitId
                && x.EffectiveFromUtc <= atUtc && (x.EffectiveToUtc is null || x.EffectiveToUtc > atUtc))
            .Select(x => (decimal?)x.ConversionFactor).SingleOrDefault();
    }

    /// <summary>Whether the base unit can hold this quantity, for example no half pieces.</summary>
    public bool HasBaseUnitPrecision(decimal baseQuantity)
        => decimal.Round(baseQuantity, _units.Single(x => x.IsInventoryBaseUnit).QuantityPrecision) == baseQuantity;

    // The whole content is checked before the first change, so a refused product stays as it was.
    private static void EnsureValidDetails(BranchProductDetails details)
    {
        ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(details.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Sku);
        if (details.Units.Count(x => x.IsInventoryBaseUnit) != 1)
            throw new ArgumentException("A product needs exactly one inventory base unit.", nameof(details));
        foreach (var unit in details.Units)
        {
            EnsureIdentity(unit.ProductUnitId, nameof(unit.ProductUnitId));
            ArgumentException.ThrowIfNullOrWhiteSpace(unit.Code); ArgumentNullException.ThrowIfNull(unit.Name);
        }

        var units = details.Units.Select(x => x.ProductUnitId).ToHashSet();
        foreach (var barcode in details.Barcodes)
        {
            EnsureIdentity(barcode.ProductBarcodeId, nameof(barcode.ProductBarcodeId));
            ArgumentException.ThrowIfNullOrWhiteSpace(barcode.Value);
            if (barcode.ProductUnitId is { } unitId && !units.Contains(unitId))
                throw new ArgumentException("A barcode refers to a unit of another product.", nameof(details));
        }

        foreach (var conversion in details.UnitConversions)
        {
            EnsureIdentity(conversion.ProductUnitConversionId, nameof(conversion.ProductUnitConversionId));
            if (!units.Contains(conversion.FromProductUnitId) || !units.Contains(conversion.ToProductUnitId))
                throw new ArgumentException("A conversion refers to a unit of another product.", nameof(details));
            if (conversion.ConversionFactor <= 0)
                throw new ArgumentOutOfRangeException(nameof(details), "The conversion factor must be positive.");
            if (conversion.EffectiveFromUtc.Kind != DateTimeKind.Utc || conversion.EffectiveToUtc is { Kind: not DateTimeKind.Utc })
                throw new ArgumentException("Timestamp must be UTC.", nameof(details));
        }
    }

    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
}
