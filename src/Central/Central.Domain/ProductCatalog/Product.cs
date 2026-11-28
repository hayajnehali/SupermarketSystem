using Central.Domain.Common;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// Central-owned Product aggregate. Product units are child entities and are changed
/// through this aggregate so its invariants remain in one consistency boundary.
/// </summary>
public sealed class Product : AggregateRoot
{
    private readonly List<ProductUnit> _units = [];

    private Product() { }

    public string Sku { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public LocalizedString? Description { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? CountryOfOriginId { get; private set; }
    public bool RequiresExpiryTracking { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public IReadOnlyCollection<ProductUnit> Units => _units.AsReadOnly();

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
            throw new ArgumentException("Category ID cannot be empty.", nameof(categoryId));
        if (brandId == Guid.Empty)
            throw new ArgumentException("Brand ID cannot be empty when provided.", nameof(brandId));
        if (countryOfOriginId == Guid.Empty)
            throw new ArgumentException("Country of origin ID cannot be empty when provided.", nameof(countryOfOriginId));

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
            throw new ArgumentException("Unit code is required.", nameof(code));
        if (_units.Any(x => string.Equals(x.Code, normalizedCode, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Unit code '{normalizedCode}' already exists for this product.");
        if (isInventoryBaseUnit && _units.Any(x => x.IsInventoryBaseUnit))
            throw new InvalidOperationException("A product can have only one inventory base unit.");

        _units.Add(ProductUnit.Create(
            normalizedCode, name, kind, isInventoryBaseUnit,
            isSellable, isOpenPackAllowed, isWeightBased, quantityPrecision));
    }

    public void Activate()
    {
        EnsureDraft();
        if (_units.Count(x => x.IsInventoryBaseUnit) != 1)
            throw new InvalidOperationException("An active product must have exactly one inventory base unit.");
        Status = ProductStatus.Active;
    }

    public void DeactivateUnit(Guid unitId)
    {
        if (Status != ProductStatus.Active)
            throw new InvalidOperationException("A product unit can only be deactivated while its product is active.");
        if (unitId == Guid.Empty)
            throw new ArgumentException("Product unit ID cannot be empty.", nameof(unitId));

        var unit = _units.SingleOrDefault(x => x.Id == unitId)
            ?? throw new InvalidOperationException($"Product unit '{unitId}' does not belong to this product.");
        if (unit.IsInventoryBaseUnit)
            throw new InvalidOperationException("The inventory base unit of an active product cannot be deactivated.");
        unit.Deactivate();
    }

    public void Deactivate()
    {
        if (Status != ProductStatus.Active)
            throw new InvalidOperationException("Only an active product can be deactivated.");
        Status = ProductStatus.Inactive;
    }

    private static void ValidateSku(string sku)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        if (sku.Length > 60)
            throw new ArgumentOutOfRangeException(nameof(sku), "SKU cannot exceed 60 characters.");
        if (sku.Any(char.IsWhiteSpace))
            throw new ArgumentException("SKU cannot contain whitespace. The value is never trimmed or normalized.", nameof(sku));
    }

    private static void ValidateLocalizedLength(LocalizedString value, int maxLength, string parameterName)
    {
        if (value.Arabic.Length > maxLength || value.English.Length > maxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Each language value cannot exceed {maxLength} characters.");
    }

    private static void ValidateOptionalLocalizedLength(LocalizedString? value, int maxLength, string parameterName)
    {
        if (value is not null)
            ValidateLocalizedLength(value, maxLength, parameterName);
    }

    private void EnsureDraft()
    {
        if (Status != ProductStatus.Draft)
            throw new InvalidOperationException("Product structure can only be changed while the product is in Draft status.");
    }
}