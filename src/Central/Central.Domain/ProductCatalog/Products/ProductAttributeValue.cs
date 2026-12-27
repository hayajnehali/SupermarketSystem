using Central.Domain.ProductCatalog.Enums;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Domain.ProductCatalog.Products;

/// <summary>
/// قيمة خاصية غير ذات هوية تقارن بحسب قيمتها وتحمل نوعاً واحداً.
/// </summary>
public sealed record ProductAttributeValue
{
    private ProductAttributeValue() { }
    private ProductAttributeValue(ProductAttributeValueType type, LocalizedString? text, decimal? number, bool? boolean, DateOnly? date)
        => (Type, Text, Number, Boolean, Date) = (type, text, number, boolean, date);

    public ProductAttributeValueType Type { get; private init; }
    public LocalizedString? Text { get; private init; }
    public decimal? Number { get; private init; }
    public bool? Boolean { get; private init; }
    public DateOnly? Date { get; private init; }

    public static ProductAttributeValue FromText(LocalizedString value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Arabic.Length > 2000 || value.English.Length > 2000) throw new ArgumentOutOfRangeException(nameof(value));
        return new(ProductAttributeValueType.Text, value, null, null, null);
    }
    public static ProductAttributeValue FromNumber(decimal value)
    {
        if (decimal.Round(value, 6) != value) throw new ArgumentOutOfRangeException(nameof(value));
        return new(ProductAttributeValueType.Number, null, value, null, null);
    }
    public static ProductAttributeValue FromBoolean(bool value) => new(ProductAttributeValueType.Boolean, null, null, value, null);
    public static ProductAttributeValue FromDate(DateOnly value) => new(ProductAttributeValueType.Date, null, null, null, value);
}
