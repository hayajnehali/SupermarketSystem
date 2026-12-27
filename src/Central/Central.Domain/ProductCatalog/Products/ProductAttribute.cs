using Central.Domain.ProductCatalog.Enums;
using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// قيمة خاصية مملوكة للمنتج ومرتبطة بتعريف مستقل.
/// </summary>
public sealed class ProductAttribute : EntityBase
{
    private ProductAttribute() { }
    public Guid ProductId { get; private set; }
    public Guid ProductAttributeDefinitionId { get; private set; }
    public ProductAttributeValueType ValueType => Value.Type;
    public ProductAttributeValue Value { get; private set; } = null!;
    public int DisplayOrder { get; private set; }

    internal static ProductAttribute Create(Guid productId, Guid definitionId, ProductAttributeValue value, int displayOrder)
    {
        if (definitionId == Guid.Empty) throw new ArgumentException("Definition identity cannot be empty.", nameof(definitionId));
        ArgumentNullException.ThrowIfNull(value);
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        return new() { ProductId = productId, ProductAttributeDefinitionId = definitionId, Value = value, DisplayOrder = displayOrder };
    }
    internal void Update(ProductAttributeValue value, int displayOrder)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Type != ValueType) throw new ArgumentException("Attribute value type cannot change for an existing product value.", nameof(value));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
        Value = value; DisplayOrder = displayOrder;
    }
}
