using Central.Domain.Common;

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
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? CountryOfOriginId { get; private set; }
    public bool RequiresExpiryTracking { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public IReadOnlyCollection<ProductUnit> Units => _units.AsReadOnly();

    public static Product Create(
        string sku,
        string name,
        Guid categoryId,
        Guid? brandId = null,
        Guid? countryOfOriginId = null,
        bool requiresExpiryTracking = false,
        string? description = null)
    {
        ValidateSku(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedName = name.Trim();
        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (normalizedName.Length > 200)
            throw new ArgumentOutOfRangeException(nameof(name), "Product name cannot exceed 200 characters.");

        if (normalizedDescription?.Length > 2000)
            throw new ArgumentOutOfRangeException(nameof(description), "Product description cannot exceed 2000 characters.");

        if (categoryId == Guid.Empty)
            throw new ArgumentException("Category ID cannot be empty.", nameof(categoryId));

        if (brandId == Guid.Empty)
            throw new ArgumentException("Brand ID cannot be empty when provided.", nameof(brandId));

        if (countryOfOriginId == Guid.Empty)
            throw new ArgumentException("Country of origin ID cannot be empty when provided.", nameof(countryOfOriginId));

        return new Product()
        {
            Sku = sku,
            Name = normalizedName,
            Description = normalizedDescription,
            CategoryId = categoryId,
            BrandId = brandId,
            CountryOfOriginId = countryOfOriginId,
            RequiresExpiryTracking = requiresExpiryTracking
        };
    }

    public void AddUnit(
        string code,
        string name,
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

    /// <summary>
    /// Deactivates a product unit without deleting it, preserving historical references.
    /// An active product must retain its inventory base unit.
    /// </summary>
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

    private void EnsureDraft()
    {
        if (Status != ProductStatus.Draft)
            throw new InvalidOperationException("Product structure can only be changed while the product is in Draft status.");
    }
}
