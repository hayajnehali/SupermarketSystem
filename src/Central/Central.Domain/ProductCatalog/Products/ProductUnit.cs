using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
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
            throw new InvalidInputException(ValidationMessageKeys.TooLong, "Product unit code cannot exceed 30 characters.", nameof(code), 30);
        if (name.Arabic.Length > 80 || name.English.Length > 80)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each product unit name language value cannot exceed 80 characters.", nameof(name), 80);
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        if (quantityPrecision > 3)
            throw new InvalidInputException(ValidationMessageKeys.AtMost, "Quantity precision cannot exceed three decimal places.", nameof(quantityPrecision), 3);
        if (isOpenPackAllowed && kind != ProductUnitKind.Package)
            throw new InvalidInputException("Product.OpenPackNeedsPackageUnit", "Open-pack behavior can only be enabled for Package units.", nameof(isOpenPackAllowed));
        if (isWeightBased && kind != ProductUnitKind.Weight)
            throw new InvalidInputException("Product.WeightBasedNeedsWeightUnit", "Weight-based behavior can only be enabled for Weight units.", nameof(isWeightBased));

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
            throw new RuleViolationException("Product.UnitAlreadyInactive", "Product unit is already inactive.");
        IsActive = false;
    }
}