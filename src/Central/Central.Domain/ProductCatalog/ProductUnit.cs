using Central.Domain.Common;

namespace Central.Domain.ProductCatalog;

/// <summary>
/// ProductUnit is an entity inside the Product aggregate; it is not an independent repository boundary.
/// </summary>
public sealed class ProductUnit : EntityBase
{
    private ProductUnit() { }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ProductUnitKind Kind { get; private set; }
    public bool IsInventoryBaseUnit { get; private set; }
    public bool IsSellable { get; private set; }
    public bool IsOpenPackAllowed { get; private set; }
    public bool IsWeightBased { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool CanBeSold => IsActive && IsSellable;
    public byte QuantityPrecision { get; private set; }

    internal static ProductUnit Create(
        string code,
        string name,
        ProductUnitKind kind,
        bool isInventoryBaseUnit,
        bool isSellable,
        bool isOpenPackAllowed,
        bool isWeightBased,
        byte quantityPrecision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedCode = code.Trim().ToUpperInvariant();
        var normalizedName = name.Trim();

        if (normalizedCode.Length > 30)
            throw new ArgumentOutOfRangeException(nameof(code), "Product unit code cannot exceed 30 characters.");

        if (normalizedName.Length > 80)
            throw new ArgumentOutOfRangeException(nameof(name), "Product unit name cannot exceed 80 characters.");

        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        if (quantityPrecision > 3)
            throw new ArgumentOutOfRangeException(nameof(quantityPrecision), "Quantity precision cannot exceed three decimal places.");

        if (isOpenPackAllowed && kind != ProductUnitKind.Package)
            throw new ArgumentException("Open-pack behavior can only be enabled for Package units.", nameof(isOpenPackAllowed));

        if (isWeightBased && kind != ProductUnitKind.Weight)
            throw new ArgumentException("Weight-based behavior can only be enabled for Weight units.", nameof(isWeightBased));

        return new ProductUnit()
        {
            Code = normalizedCode,
            Name = normalizedName,
            Kind = kind,
            IsInventoryBaseUnit = isInventoryBaseUnit,
            IsSellable = isSellable,
            IsOpenPackAllowed = isOpenPackAllowed,
            IsWeightBased = isWeightBased,
            QuantityPrecision = quantityPrecision
        };
    }

    internal void Deactivate()
    {
        if (!IsActive)
            throw new InvalidOperationException("Product unit is already inactive.");

        IsActive = false;
    }
}
