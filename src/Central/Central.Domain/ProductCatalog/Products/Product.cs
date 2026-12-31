using Central.Domain.ProductCatalog.Enums;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// يمثّل Aggregate المنتج في النظام المركزي؛ يجمع بيانات المنتج ووحدات المخزون والبيع التابعة له ويضمن تطبيق قواعدها من خلال جذر تجميع واحد.
/// </summary>
public sealed class Product : AggregateRoot
{
    private readonly List<ProductUnit> _units = [];
    private readonly List<ProductBarcode> _barcodes = [];
    private readonly List<ProductUnitConversion> _unitConversions = [];
    private readonly List<CompositeProductComponent> _components = [];
    private readonly List<ProductAttribute> _attributes = [];
    private readonly List<ProductMedia> _media = [];
    private readonly List<ProductBranchAvailability> _branchAvailability = [];

    private Product() { }

    public string Sku { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public LocalizedString? Description { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? CountryOfOriginId { get; private set; }
    public bool RequiresExpiryTracking { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public DateTime? DeactivatedAtUtc { get; private set; }
    public Guid? DeactivatedByUserId { get; private set; }
    public IReadOnlyCollection<ProductUnit> Units => _units.AsReadOnly();
    public IReadOnlyCollection<ProductBarcode> Barcodes => _barcodes.AsReadOnly();
    public IReadOnlyCollection<ProductUnitConversion> UnitConversions => _unitConversions.AsReadOnly();
    public IReadOnlyCollection<CompositeProductComponent> Components => _components.AsReadOnly();
    public IReadOnlyCollection<ProductAttribute> Attributes => _attributes.AsReadOnly();
    public IReadOnlyCollection<ProductMedia> Media => _media.AsReadOnly();
    public IReadOnlyCollection<ProductBranchAvailability> BranchAvailability => _branchAvailability.AsReadOnly();

    public static Product Create(
        string sku,
        LocalizedString name,
        Guid categoryId,
        Guid? brandId = null,
        Guid? countryOfOriginId = null,
        bool requiresExpiryTracking = false,
        LocalizedString? description = null)
    {
        ValidateSku(sku);
        ArgumentNullException.ThrowIfNull(name);
        ValidateLocalizedLength(name, 200, nameof(name));
        ValidateOptionalLocalizedLength(description, 2000, nameof(description));

        if (categoryId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.Required, "Category ID cannot be empty.", nameof(categoryId));
        if (brandId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Brand ID cannot be empty when provided.", nameof(brandId));
        if (countryOfOriginId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Country of origin ID cannot be empty when provided.", nameof(countryOfOriginId));

        return new Product
        {
            Sku = sku,
            Name = name,
            Description = description,
            CategoryId = categoryId,
            BrandId = brandId,
            CountryOfOriginId = countryOfOriginId,
            RequiresExpiryTracking = requiresExpiryTracking
        };
    }

    /// <summary>
    /// يحدّث البيانات الوصفية للمنتج دون تغيير SKU أو هويته، فلا تتأثر الفواتير والحركات التاريخية.
    /// </summary>
    public void UpdateDetails(LocalizedString name, LocalizedString? description, Guid categoryId)
    {
        if (Status == ProductStatus.Inactive)
            throw new RuleViolationException("Product.Inactive", "An inactive product cannot be modified.");
        ArgumentNullException.ThrowIfNull(name);
        ValidateLocalizedLength(name, 200, nameof(name));
        ValidateOptionalLocalizedLength(description, 2000, nameof(description));
        if (categoryId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.Required, "Category ID cannot be empty.", nameof(categoryId));

        Name = name;
        Description = description;
        CategoryId = categoryId;
    }

    public void AddUnit(
        string code,
        LocalizedString name,
        ProductUnitKind kind,
        bool isInventoryBaseUnit,
        bool isSellable,
        bool isOpenPackAllowed,
        bool isWeightBased,
        byte quantityPrecision)
    {
        EnsureDraft();

        var normalizedCode = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedCode))
            throw new InvalidInputException(ValidationMessageKeys.Required, "Unit code is required.", nameof(code));
        if (_units.Any(x => string.Equals(x.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
            throw new RuleViolationException("Product.UnitCodeExists", $"Unit code '{normalizedCode}' already exists for this product.", normalizedCode);
        if (isInventoryBaseUnit && _units.Any(x => x.IsInventoryBaseUnit))
            throw new RuleViolationException("Product.BaseUnitExists", "A product can have only one inventory base unit.");

        _units.Add(ProductUnit.Create(
            Id, normalizedCode, name, kind, isInventoryBaseUnit,
            isSellable, isOpenPackAllowed, isWeightBased, quantityPrecision));
    }

    public void Activate()
    {
        EnsureDraft();
        if (_units.Count(x => x.IsInventoryBaseUnit) != 1)
            throw new RuleViolationException("Product.BaseUnitRequired", "An active product must have exactly one inventory base unit.");
        Status = ProductStatus.Active;
    }

    public void DeactivateUnit(Guid unitId)
    {
        if (Status != ProductStatus.Active)
            throw new RuleViolationException("Product.NotActive", "A product unit can only be deactivated while its product is active.");
        if (unitId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.Required, "Product unit ID cannot be empty.", nameof(unitId));

        var unit = _units.SingleOrDefault(x => x.Id == unitId)
            ?? throw new RuleViolationException("Product.UnitNotFound", $"Product unit '{unitId}' does not belong to this product.");
        if (unit.IsInventoryBaseUnit)
            throw new RuleViolationException("Product.BaseUnitCannotBeDeactivated", "The inventory base unit of an active product cannot be deactivated.");
        unit.Deactivate();
    }

    public void AddBarcode(string value, ProductBarcodeType type, Guid? productUnitId = null, bool isPrimary = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var canonicalValue = value.Trim();
        ProductBarcode.EnsureValidBarcode(canonicalValue, type);
        if (productUnitId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Product unit identity cannot be empty when provided.", nameof(productUnitId));
        if (productUnitId.HasValue && !_units.Any(x => x.Id == productUnitId.Value))
            throw new RuleViolationException("Product.UnitNotFound", "The barcode unit does not belong to this product.");
        if (_barcodes.Any(x => x.IsActive && string.Equals(x.Value, canonicalValue, StringComparison.Ordinal)))
            throw new RuleViolationException("Product.BarcodeExists", "An active barcode value already exists for this product.");
        if (isPrimary)
            foreach (var barcode in _barcodes.Where(x => x.IsActive && x.IsPrimary)) barcode.ClearPrimary();
        _barcodes.Add(ProductBarcode.Create(Id, canonicalValue, type, productUnitId, isPrimary));
    }

    public void DeactivateBarcode(Guid barcodeId, DateTime deactivatedAtUtc)
    {
        if (barcodeId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Barcode identity cannot be empty.", nameof(barcodeId));
        (_barcodes.SingleOrDefault(x => x.Id == barcodeId) ?? throw new RuleViolationException("Product.BarcodeNotFound", "Barcode does not belong to this product.")).Deactivate(deactivatedAtUtc);
    }

    public void AddUnitConversion(Guid fromProductUnitId, Guid toProductUnitId, decimal conversionFactor,
        DateTime effectiveFromUtc, DateTime? effectiveToUtc = null)
    {
        var from = _units.SingleOrDefault(x => x.Id == fromProductUnitId)
            ?? throw new RuleViolationException("Product.SourceUnitNotFound", "Source unit does not belong to this product.");
        var to = _units.SingleOrDefault(x => x.Id == toProductUnitId)
            ?? throw new RuleViolationException("Product.TargetUnitNotFound", "Target unit does not belong to this product.");
        if (!from.IsActive || !to.IsActive) throw new RuleViolationException("Product.ConversionUnitInactive", "Conversions require active product units.");
        var conversion = ProductUnitConversion.Create(Id, fromProductUnitId, toProductUnitId, conversionFactor, effectiveFromUtc, effectiveToUtc);
        if (_unitConversions.Any(existing => existing.Overlaps(conversion)))
            throw new RuleViolationException("Product.ConversionPeriodOverlap", "Conversion periods for the same unit direction cannot overlap.");
        _unitConversions.Add(conversion);
    }

    public void EndUnitConversion(Guid conversionId, DateTime effectiveToUtc)
    {
        if (conversionId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Conversion identity cannot be empty.", nameof(conversionId));
        (_unitConversions.SingleOrDefault(x => x.Id == conversionId) ?? throw new RuleViolationException("Product.ConversionNotFound", "Conversion does not belong to this product.")).EndAt(effectiveToUtc);
    }

    public void AddCompositeComponent(Guid componentProductId, Guid componentProductUnitId, decimal componentQuantity,
        DateTime effectiveFromUtc, DateTime? effectiveToUtc = null)
    {
        if (componentProductId == Id) throw new RuleViolationException("Product.ComponentIsProductItself", "A product cannot contain itself as a component.");
        if (componentProductId == Guid.Empty || componentProductUnitId == Guid.Empty)
            throw new InvalidInputException(ValidationMessageKeys.Required, "Component product and unit identities are required.");
        var component = CompositeProductComponent.Create(Id, componentProductId, componentProductUnitId, componentQuantity,
            effectiveFromUtc, effectiveToUtc);
        if (_components.Any(existing => existing.ComponentProductId == componentProductId &&
            existing.ComponentProductUnitId == componentProductUnitId && existing.Overlaps(component)))
            throw new RuleViolationException("Product.ComponentPeriodOverlap", "Composite component periods cannot overlap for the same product unit.");
        _components.Add(component);
    }

    public void EndCompositeComponent(Guid componentId, DateTime effectiveToUtc)
    {
        if (componentId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Component identity cannot be empty.", nameof(componentId));
        (_components.SingleOrDefault(x => x.Id == componentId) ?? throw new RuleViolationException("Product.ComponentNotFound", "Component does not belong to this product.")).EndAt(effectiveToUtc);
    }

    public void SetAttribute(Guid definitionId, ProductAttributeValueType definitionValueType, Guid? definitionCategoryId,
        IReadOnlySet<Guid> applicableCategoryIds, ProductAttributeValue value, int displayOrder)
    {
        if (definitionId == Guid.Empty) throw new ArgumentException("Definition identity cannot be empty.", nameof(definitionId));
        ArgumentNullException.ThrowIfNull(applicableCategoryIds); ArgumentNullException.ThrowIfNull(value);
        if (!Enum.IsDefined(definitionValueType)) throw new ArgumentOutOfRangeException(nameof(definitionValueType));
        if (definitionCategoryId == Guid.Empty) throw new ArgumentException("Definition category identity cannot be empty when provided.", nameof(definitionCategoryId));
        if (definitionCategoryId.HasValue && !applicableCategoryIds.Contains(definitionCategoryId.Value))
            throw new InvalidOperationException("Category-scoped attribute definition is not available to this product category.");
        if (definitionValueType != value.Type) throw new ArgumentException("Attribute value must match its definition type.", nameof(value));

        var existing = _attributes.SingleOrDefault(x => x.ProductAttributeDefinitionId == definitionId);
        if (existing is null) _attributes.Add(ProductAttribute.Create(Id, definitionId, value, displayOrder));
        else existing.Update(value, displayOrder);
    }

    public void AddMedia(string storageKey, ProductMediaType mediaType, string contentType, long sizeBytes,
        ReadOnlySpan<byte> sha256Hash, string? originalFileName, LocalizedString? altText, int displayOrder, bool isPrimary = false)
    {
        var media = ProductMedia.Create(Id, storageKey, mediaType, contentType, sizeBytes, sha256Hash, originalFileName, altText, displayOrder, isPrimary);
        if (isPrimary)
            foreach (var item in _media.Where(x => x.IsActive && x.IsPrimary)) item.ClearPrimary();
        _media.Add(media);
    }

    /// <summary>
    /// يضيف فترة إتاحة مركزية للمنتج والفرع، ويرفض أي تداخل زمني مع فتراته السابقة.
    /// </summary>
    public void ScheduleBranchAvailability(Guid branchId, ProductBranchAvailabilityStatus status,
        DateTime effectiveFromUtc, DateTime? effectiveToUtc, DateTime updatedAtUtc, Guid updatedByUserId)
    {
        var availability = ProductBranchAvailability.Create(Id, branchId, status, effectiveFromUtc, effectiveToUtc,
            updatedAtUtc, updatedByUserId);
        if (_branchAvailability.Any(existing => existing.BranchId == branchId && existing.Overlaps(availability)))
            throw new InvalidOperationException("Availability periods for the same product and branch cannot overlap.");
        _branchAvailability.Add(availability);
    }

    public void DeactivateMedia(Guid mediaId, DateTime deactivatedAtUtc)
    {
        if (mediaId == Guid.Empty) throw new ArgumentException("Media identity cannot be empty.", nameof(mediaId));
        (_media.SingleOrDefault(x => x.Id == mediaId) ?? throw new InvalidOperationException("Media does not belong to this product.")).Deactivate(deactivatedAtUtc);
    }

    public void Deactivate()
    {
        if (Status != ProductStatus.Active)
            throw new RuleViolationException("Product.NotActive", "Only an active product can be deactivated.");
        Status = ProductStatus.Inactive;
    }

    private static void ValidateSku(string sku)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        if (sku.Length > 60)
            throw new InvalidInputException(ValidationMessageKeys.TooLong, "SKU cannot exceed 60 characters.", nameof(sku), 60);
        if (sku.Any(char.IsWhiteSpace))
            throw new InvalidInputException("Product.SkuHasWhitespace", "SKU cannot contain whitespace. The value is never trimmed or normalized.", nameof(sku));
    }

    private static void ValidateLocalizedLength(LocalizedString value, int maxLength, string parameterName)
    {
        if (value.Arabic.Length > maxLength || value.English.Length > maxLength)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, $"Each language value cannot exceed {maxLength} characters.", parameterName, maxLength);
    }

    private static void ValidateOptionalLocalizedLength(LocalizedString? value, int maxLength, string parameterName)
    {
        if (value is not null)
            ValidateLocalizedLength(value, maxLength, parameterName);
    }

    private void EnsureDraft()
    {
        if (Status != ProductStatus.Draft)
            throw new RuleViolationException("Product.NotDraft", "Product structure can only be changed while the product is in Draft status.");
    }
}
