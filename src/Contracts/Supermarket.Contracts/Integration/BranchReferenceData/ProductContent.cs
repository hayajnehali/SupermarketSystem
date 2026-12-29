namespace Supermarket.Contracts.Integration.BranchReferenceData;

/// <summary>
/// المنتج كما يصل إلى الفرع مع وحداته وباركوداته وتحويلاته؛ المسودات لا تُرسل.
/// </summary>
public sealed record ProductContent(
    Guid ProductId,
    string Sku,
    string NameAr,
    string NameEn,
    bool RequiresExpiryTracking,
    bool IsActive,
    IReadOnlyList<ProductUnitContent> Units,
    IReadOnlyList<ProductBarcodeContent> Barcodes,
    IReadOnlyList<ProductUnitConversionContent> UnitConversions);

/// <summary>A unit of the product; an inactive unit stays in the content.</summary>
public sealed record ProductUnitContent(
    Guid ProductUnitId,
    string Code,
    string NameAr,
    string NameEn,
    bool IsInventoryBaseUnit,
    bool IsSellable,
    bool IsOpenPackAllowed,
    bool IsWeightBased,
    byte QuantityPrecision,
    bool IsActive);

/// <summary>A barcode of the product, or of one of its units.</summary>
public sealed record ProductBarcodeContent(Guid ProductBarcodeId, string Value, Guid? ProductUnitId, bool IsActive);

/// <summary>How many target units one source unit holds, during a period.</summary>
public sealed record ProductUnitConversionContent(
    Guid ProductUnitConversionId,
    Guid FromProductUnitId,
    Guid ToProductUnitId,
    decimal ConversionFactor,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc);
