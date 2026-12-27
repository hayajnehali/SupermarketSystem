using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// نوع القيمة المنسوخة لصفة المنتج في بند الفاتورة وقت إكمال البيع.
/// </summary>
public enum SalesInvoiceAttributeValueType : byte { Text = 1, Number = 2, Boolean = 3, Date = 4 }

/// <summary>
/// لقطة تاريخية غير مرتبطة بتعريف الصفة الحالي في الكتالوج.
/// </summary>
public sealed class SalesInvoiceLineAttributeSnapshot : EntityBase
{
    private SalesInvoiceLineAttributeSnapshot() { }
    public string AttributeCode { get; private set; } = string.Empty;
    public string AttributeNameAr { get; private set; } = string.Empty;
    public string AttributeNameEn { get; private set; } = string.Empty;
    public SalesInvoiceAttributeValueType ValueType { get; private set; }
    public string? TextValueAr { get; private set; }
    public string? TextValueEn { get; private set; }
    public decimal? NumberValue { get; private set; }
    public bool? BooleanValue { get; private set; }
    public DateOnly? DateValue { get; private set; }
    public int DisplayOrder { get; private set; }

    internal static SalesInvoiceLineAttributeSnapshot Create(SalesInvoiceLineAttributeSnapshotInput input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input.AttributeCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.AttributeNameAr);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.AttributeNameEn);
        if (input.AttributeCode.Length > 80 || input.AttributeNameAr.Length > 120 || input.AttributeNameEn.Length > 120)
            throw new ArgumentOutOfRangeException(nameof(input));
        if (!Enum.IsDefined(input.ValueType)) throw new ArgumentOutOfRangeException(nameof(input.ValueType));
        if (input.DisplayOrder < 0) throw new ArgumentOutOfRangeException(nameof(input.DisplayOrder));
        var valid = input.ValueType switch
        {
            SalesInvoiceAttributeValueType.Text => input.TextValueAr is not null && input.TextValueEn is not null &&
                (input.TextValueAr.Length > 2000 || input.TextValueEn.Length > 2000 ? false :
                    !string.IsNullOrWhiteSpace(input.TextValueAr) || !string.IsNullOrWhiteSpace(input.TextValueEn)) &&
                input.NumberValue is null && input.BooleanValue is null && input.DateValue is null,
            SalesInvoiceAttributeValueType.Number => input.TextValueAr is null && input.TextValueEn is null &&
                input.NumberValue.HasValue && input.BooleanValue is null && input.DateValue is null,
            SalesInvoiceAttributeValueType.Boolean => input.TextValueAr is null && input.TextValueEn is null &&
                input.NumberValue is null && input.BooleanValue.HasValue && input.DateValue is null,
            _ => input.TextValueAr is null && input.TextValueEn is null && input.NumberValue is null &&
                input.BooleanValue is null && input.DateValue.HasValue
        };
        if (!valid) throw new ArgumentException("Attribute snapshot must contain exactly the typed value group required by ValueType.", nameof(input));
        return new SalesInvoiceLineAttributeSnapshot { AttributeCode = input.AttributeCode,
            AttributeNameAr = input.AttributeNameAr, AttributeNameEn = input.AttributeNameEn,
            ValueType = input.ValueType, TextValueAr = input.TextValueAr, TextValueEn = input.TextValueEn,
            NumberValue = input.NumberValue, BooleanValue = input.BooleanValue, DateValue = input.DateValue,
            DisplayOrder = input.DisplayOrder };
    }
}

/// <summary>
/// مدخل لقطة الصفة الذي يقدمه Application من إسقاط الكتالوج عند إكمال الفاتورة.
/// </summary>
public sealed record SalesInvoiceLineAttributeSnapshotInput(string AttributeCode, string AttributeNameAr,
    string AttributeNameEn, SalesInvoiceAttributeValueType ValueType, string? TextValueAr, string? TextValueEn,
    decimal? NumberValue, bool? BooleanValue, DateOnly? DateValue, int DisplayOrder);
