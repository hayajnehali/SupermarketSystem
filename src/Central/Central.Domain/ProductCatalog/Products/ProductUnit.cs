using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// يمثّل وحدة قياس أو بيع تابعة لـ Product Aggregate؛ لا يملك مستودعاً مستقلاً وتُدار دورة حياته من خلال المنتج لضمان قواعد وحدة المخزون والبيع.
/// </summary>
public sealed class ProductUnit : EntityBase
{
    private ProductUnit() { }

    public Guid ProductId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public ProductUnitKind Kind { get; private set; }
    public bool IsInventoryBaseUnit { get; private set; }
    public bool IsSellable { get; private set; }
    public bool IsOpenPackAllowed { get; private set; }
    public bool IsWeightBased { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool CanBeSold => IsActive && IsSellable;
    public byte QuantityPrecision { get; private set; }

    internal static ProductUnit Create(
        Guid productId,
        string code,
        LocalizedString name,
        ProductUnitKind kind,
        bool isInventoryBaseUnit,
        bool isSellable,
        bool isOpenPackAllowed,
        bool isWeightBased,
        byte quantityPrecision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(name);
        var normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length > 30)
            throw new ArgumentOutOfRangeException(nameof(code), "Product unit code cannot exceed 30 characters.");
        if (name.Arabic.Length > 80 || name.English.Length > 80)
            throw new ArgumentOutOfRangeException(nameof(name), "Each product unit name language value cannot exceed 80 characters.");
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        if (quantityPrecision > 3)
            throw new ArgumentOutOfRangeException(nameof(quantityPrecision), "Quantity precision cannot exceed three decimal places.");
        if (isOpenPackAllowed && kind != ProductUnitKind.Package)
            throw new ArgumentException("Open-pack behavior can only be enabled for Package units.", nameof(isOpenPackAllowed));
        if (isWeightBased && kind != ProductUnitKind.Weight)
            throw new ArgumentException("Weight-based behavior can only be enabled for Weight units.", nameof(isWeightBased));

        return new ProductUnit
        {
            ProductId = productId,
            Code = normalizedCode,
            Name = name,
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