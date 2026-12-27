using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يمثل سطراً تابعاً لفاتورة POS ويحفظ هوية المنتج والوحدة وأسعارهما وأسماءهما وقت البيع،
/// ولا يعيد قراءة بيانات الكتالوج أو الأسعار الحالية بعد إنشاء اللقطة.
/// </summary>
public sealed class SalesInvoiceLine : EntityBase
{
    private readonly List<SalesInvoiceLineAttributeSnapshot> _attributeSnapshots = [];
    private SalesInvoiceLine()
    {
    }

    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string Sku { get; private set; } = null!;
    public string ProductNameAr { get; private set; } = null!;
    public string ProductNameEn { get; private set; } = null!;
    public string UnitNameAr { get; private set; } = null!;
    public string UnitNameEn { get; private set; } = null!;
    public string UnitCode { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal BaseQuantity { get; private set; }
    public decimal ConversionFactorSnapshot { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal GrossLineAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetLineAmount { get; private set; }
    public byte? WeightSource { get; private set; }
    public Guid? ManualWeightEnteredByEmployeeId { get; private set; }
    public IReadOnlyCollection<SalesInvoiceLineAttributeSnapshot> GetAttributeSnapshots() => _attributeSnapshots.AsReadOnly();

    internal void AttachCompletionAttributeSnapshots(IEnumerable<SalesInvoiceLineAttributeSnapshot> snapshots)
        => _attributeSnapshots.AddRange(snapshots);

    /// <summary>
    /// ينشئ لقطة سطر بيع بعد التحقق من الهويات والقيم الموجبة والعلاقات الحسابية؛ لا يطبق تقريباً على الكميات أو الأموال.
    /// </summary>
    internal static SalesInvoiceLine Create(
        int lineNumber,
        Guid productId,
        Guid productUnitId,
        string sku,
        string productNameAr,
        string productNameEn,
        string unitNameAr,
        string unitNameEn,
        string unitCode,
        decimal quantity,
        decimal baseQuantity,
        decimal conversionFactorSnapshot,
        decimal unitPrice,
        decimal grossLineAmount,
        decimal discountAmount,
        byte? weightSource,
        Guid? manualWeightEnteredByEmployeeId)
    {
        EnsureIdentity(productId, nameof(productId));
        EnsureIdentity(productUnitId, nameof(productUnitId));
        if (lineNumber <= 0) throw new ArgumentOutOfRangeException(nameof(lineNumber));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (baseQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(baseQuantity));
        if (conversionFactorSnapshot <= 0) throw new ArgumentOutOfRangeException(nameof(conversionFactorSnapshot));
        if (unitPrice < 0 || grossLineAmount < 0 || discountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Amounts cannot be negative.");
        if (discountAmount > grossLineAmount)
            throw new ArgumentException("Discount cannot exceed gross line amount.", nameof(discountAmount));
        if (quantity * unitPrice != grossLineAmount)
            throw new ArgumentException("Gross line amount must equal quantity multiplied by the snapshotted unit price.", nameof(grossLineAmount));
        if (weightSource is not null and not 1 and not 2)
            throw new ArgumentOutOfRangeException(nameof(weightSource));
        if ((weightSource == 2) != (manualWeightEnteredByEmployeeId.HasValue))
            throw new ArgumentException("A manual weight actor is required exactly when WeightSource is Manual.");
        if (manualWeightEnteredByEmployeeId == Guid.Empty)
            throw new ArgumentException("Manual weight actor cannot be empty.", nameof(manualWeightEnteredByEmployeeId));

        ValidateText(sku, 60, nameof(sku));
        ValidateText(productNameAr, 200, nameof(productNameAr));
        ValidateText(productNameEn, 200, nameof(productNameEn));
        ValidateText(unitNameAr, 80, nameof(unitNameAr));
        ValidateText(unitNameEn, 80, nameof(unitNameEn));
        ValidateText(unitCode, 30, nameof(unitCode));

        return new SalesInvoiceLine
        {
            LineNumber = lineNumber,
            ProductId = productId,
            ProductUnitId = productUnitId,
            Sku = sku.Trim(),
            // Localized names are historical snapshots; preserve the exact source text.
            ProductNameAr = productNameAr,
            ProductNameEn = productNameEn,
            UnitNameAr = unitNameAr,
            UnitNameEn = unitNameEn,
            UnitCode = unitCode.Trim(),
            Quantity = quantity,
            BaseQuantity = baseQuantity,
            ConversionFactorSnapshot = conversionFactorSnapshot,
            UnitPrice = unitPrice,
            GrossLineAmount = grossLineAmount,
            DiscountAmount = discountAmount,
            NetLineAmount = grossLineAmount - discountAmount,
            WeightSource = weightSource,
            ManualWeightEnteredByEmployeeId = manualWeightEnteredByEmployeeId
        };
    }

    private static void EnsureIdentity(Guid value, string name)
    {
        if (value == Guid.Empty) throw new ArgumentException("Identifier cannot be empty.", name);
    }

    private static void ValidateText(string value, int maxLength, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new ArgumentException($"Value is required and cannot exceed {maxLength} characters.", name);
    }
}
