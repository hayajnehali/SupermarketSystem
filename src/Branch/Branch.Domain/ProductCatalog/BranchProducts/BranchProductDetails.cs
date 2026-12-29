using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Domain.ProductCatalog.BranchProducts;

/// <summary>
/// بيانات المنتج كما قررها المركز، ومعها وحداته وباركوداته وتحويلاته كلها.
/// </summary>
public sealed record BranchProductDetails(
    string Sku,
    LocalizedString Name,
    bool RequiresExpiryTracking,
    bool IsActive,
    IReadOnlyCollection<BranchProductUnitDetails> Units,
    IReadOnlyCollection<BranchProductBarcodeDetails> Barcodes,
    IReadOnlyCollection<BranchProductUnitConversionDetails> UnitConversions);

/// <summary>بيانات وحدة واحدة كما قررها المركز.</summary>
public sealed record BranchProductUnitDetails(
    Guid ProductUnitId, string Code, LocalizedString Name, bool IsInventoryBaseUnit, bool IsSellable,
    bool IsOpenPackAllowed, bool IsWeightBased, byte QuantityPrecision, bool IsActive);

/// <summary>بيانات باركود واحد كما قررها المركز.</summary>
public sealed record BranchProductBarcodeDetails(Guid ProductBarcodeId, string Value, Guid? ProductUnitId, bool IsActive);

/// <summary>بيانات تحويل واحد بين وحدتين كما قررها المركز.</summary>
public sealed record BranchProductUnitConversionDetails(
    Guid ProductUnitConversionId, Guid FromProductUnitId, Guid ToProductUnitId, decimal ConversionFactor,
    DateTime EffectiveFromUtc, DateTime? EffectiveToUtc);
