using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// نوع ترميز الباركود المعتمد في كتالوج المنتج المركزي.
/// </summary>
public enum ProductBarcodeType : byte
{
    Ean13 = 1, Ean8 = 2, UpcA = 3, UpcE = 4, Itf14 = 5,
    Code128 = 6, Gs1_128 = 7, QrCode = 8, Gs1DataMatrix = 9
}

/// <summary>
/// باركود تابع للمنتج يحفظ القيمة بعد إزالة الفراغات الطرفية.
/// </summary>
public sealed class ProductBarcode : EntityBase
{
    private ProductBarcode() { }
    public Guid ProductId { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public ProductBarcodeType Type { get; private set; }
    public Guid? ProductUnitId { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime? DeactivatedAtUtc { get; private set; }

    internal static ProductBarcode Create(Guid productId, string value, ProductBarcodeType type, Guid? productUnitId, bool isPrimary)
    {
        EnsureValidBarcode(value, type);
        if (productUnitId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Product unit identity cannot be empty when provided.", nameof(productUnitId));
        return new() { ProductId = productId, Value = value, Type = type, ProductUnitId = productUnitId, IsPrimary = isPrimary };
    }

    internal static void EnsureValidBarcode(string value, ProductBarcodeType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > 64) throw new ArgumentOutOfRangeException(nameof(value));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (value.Any(char.IsWhiteSpace)) throw new InvalidInputException("Product.BarcodeHasWhitespace", "Only surrounding barcode whitespace may be trimmed.", nameof(value));
        if (type is ProductBarcodeType.Ean13 or ProductBarcodeType.Ean8 or ProductBarcodeType.UpcA or ProductBarcodeType.UpcE or ProductBarcodeType.Itf14)
        {
            var expectedLength = type switch
            {
                ProductBarcodeType.Ean13 => 13,
                ProductBarcodeType.Ean8 => 8,
                ProductBarcodeType.UpcA or ProductBarcodeType.UpcE => 12,
                ProductBarcodeType.Itf14 => 14,
                _ => 0
            };
            if (type == ProductBarcodeType.UpcE)
            {
                if (value.Length != 8 || value.Any(c => c is < '0' or > '9'))
                    throw new InvalidInputException("Product.BarcodeLength", "UpcE requires exactly 8 decimal digits.", nameof(value), type, 8);
                if (!HasValidGtinCheckDigit(ExpandUpcE(value))) throw new InvalidInputException("Product.BarcodeCheckDigit", "UpcE has an invalid check digit.", nameof(value), type);
            }
            else
            {
                if (value.Length != expectedLength || value.Any(c => c is < '0' or > '9'))
                    throw new InvalidInputException("Product.BarcodeLength", $"{type} requires exactly {expectedLength} decimal digits.", nameof(value), type, expectedLength);
                if (!HasValidGtinCheckDigit(value)) throw new InvalidInputException("Product.BarcodeCheckDigit", $"{type} has an invalid check digit.", nameof(value), type);
            }
        }
    }

    internal void ClearPrimary() => IsPrimary = false;
    internal void Deactivate(DateTime atUtc)
    {
        if (!IsActive) throw new RuleViolationException("Product.BarcodeAlreadyInactive", "Barcode is already inactive.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", nameof(atUtc));
        IsActive = false; IsPrimary = false; DeactivatedAtUtc = atUtc;
    }

    private static bool HasValidGtinCheckDigit(string value)
    {
        var sum = 0;
        var weight = 3;
        for (var i = value.Length - 2; i >= 0; i--)
        {
            sum += (value[i] - '0') * weight;
            weight = weight == 3 ? 1 : 3;
        }
        return (10 - sum % 10) % 10 == value[^1] - '0';
    }

    private static string ExpandUpcE(string value)
    {
        var numberSystem = value[0]; var d1 = value[1]; var d2 = value[2]; var d3 = value[3];
        var d4 = value[4]; var d5 = value[5]; var d6 = value[6]; var check = value[7];
        var body = d6 switch
        {
            '0' or '1' or '2' => string.Concat(numberSystem, d1, d2, d6, "0000", d3, d4, d5),
            '3' => string.Concat(numberSystem, d1, d2, d3, "00000", d4, d5),
            '4' => string.Concat(numberSystem, d1, d2, d3, d4, "00000", d5),
            _ => string.Concat(numberSystem, d1, d2, d3, d4, d5, "0000", d6)
        };
        return string.Concat(body, check);
    }
}

/// <summary>
/// تحويل مؤرخ واتجاهي بين وحدتين للمنتج نفسه.
/// </summary>
public sealed class ProductUnitConversion : EntityBase
{
    private ProductUnitConversion() { }
    public Guid ProductId { get; private set; }
    public Guid FromProductUnitId { get; private set; }
    public Guid ToProductUnitId { get; private set; }
    public decimal ConversionFactor { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static ProductUnitConversion Create(Guid productId, Guid fromId, Guid toId, decimal factor, DateTime fromUtc, DateTime? toUtc)
    {
        if (fromId == Guid.Empty || toId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Conversion unit identities are required.");
        if (fromId == toId) throw new InvalidInputException("Product.ConversionUnitsSame", "Conversion units must be different.");
        if (factor <= 0 || decimal.Round(factor, 6) != factor) throw new ArgumentOutOfRangeException(nameof(factor));
        EnsureUtc(fromUtc, nameof(fromUtc)); ValidatePeriod(fromUtc, toUtc);
        return new() { ProductId = productId, FromProductUnitId = fromId, ToProductUnitId = toId, ConversionFactor = factor,
            EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }

    internal bool Overlaps(ProductUnitConversion other) => FromProductUnitId == other.FromProductUnitId &&
        ToProductUnitId == other.ToProductUnitId && EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) &&
        other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);

    internal void EndAt(DateTime atUtc)
    {
        if (!IsActive || EffectiveToUtc.HasValue) throw new RuleViolationException("Product.ConversionAlreadyEnded", "Conversion is already inactive or closed.");
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc <= EffectiveFromUtc)
            throw new InvalidInputException(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.", nameof(atUtc));
        EffectiveToUtc = atUtc; IsActive = false;
    }

    private static void ValidatePeriod(DateTime fromUtc, DateTime? toUtc)
    {
        if (toUtc.HasValue) { EnsureUtc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}

/// <summary>
/// مكون مؤرخ تابع لتعريف منتج مركب.
/// </summary>
public sealed class CompositeProductComponent : EntityBase
{
    private CompositeProductComponent() { }
    public Guid CompositeProductId { get; private set; }
    public Guid ComponentProductId { get; private set; }
    public Guid ComponentProductUnitId { get; private set; }
    public decimal ComponentQuantity { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static CompositeProductComponent Create(Guid compositeProductId, Guid productId, Guid unitId, decimal quantity, DateTime fromUtc, DateTime? toUtc)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Component product and unit identities are required.");
        if (quantity <= 0 || decimal.Round(quantity, 3) != quantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        EnsureUtc(fromUtc, nameof(fromUtc));
        if (toUtc.HasValue) { EnsureUtc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
        return new() { CompositeProductId = compositeProductId, ComponentProductId = productId, ComponentProductUnitId = unitId, ComponentQuantity = quantity,
            EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }

    internal bool Overlaps(CompositeProductComponent other) => EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) &&
        other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);

    internal void EndAt(DateTime atUtc)
    {
        if (!IsActive || EffectiveToUtc.HasValue) throw new RuleViolationException("Product.ComponentAlreadyEnded", "Component is already inactive or closed.");
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc <= EffectiveFromUtc)
            throw new InvalidInputException(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.", nameof(atUtc));
        EffectiveToUtc = atUtc; IsActive = false;
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}
