using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.ValueObjects;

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

    public Guid SalesInvoiceId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string Sku { get; private set; } = null!;
    public LocalizedString ProductName { get; private set; } = null!;
    public LocalizedString UnitName { get; private set; } = null!;
    public string UnitCode { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    /// <summary>The same quantity in the inventory base unit, which is what leaves the stock.</summary>
    public decimal BaseQuantity { get; private set; }
    public decimal ConversionFactorSnapshot { get; private set; }
    public decimal UnitPrice { get; private set; }
    /// <summary>Quantity times price, never rounded: three decimals of each give up to six.</summary>
    public decimal GrossLineAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetLineAmount { get; private set; }
    public WeightSource? WeightSource { get; private set; }
    public Guid? ManualWeightEnteredByEmployeeId { get; private set; }

    public IReadOnlyCollection<SalesInvoiceLineAttributeSnapshot> GetAttributeSnapshots() => _attributeSnapshots.AsReadOnly();

    internal void AttachCompletionAttributeSnapshots(IEnumerable<SalesInvoiceLineAttributeSnapshot> snapshots)
        => _attributeSnapshots.AddRange(snapshots);

    /// <summary>
    /// ينشئ لقطة سطر بيع بعد التحقق من الهويات والقيم الموجبة؛ لا يطبق تقريباً على الكميات أو الأموال.
    /// </summary>
    internal static SalesInvoiceLine Create(Guid salesInvoiceId, int lineNumber, SalesInvoiceLineItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureIdentity(salesInvoiceId, nameof(salesInvoiceId));
        EnsureIdentity(item.ProductId, nameof(item));
        EnsureIdentity(item.ProductUnitId, nameof(item));
        if (lineNumber <= 0) throw new ArgumentOutOfRangeException(nameof(lineNumber));
        if (item.Quantity <= 0) throw new ArgumentOutOfRangeException(nameof(item), "The quantity must be positive.");
        if (item.ConversionFactor <= 0) throw new ArgumentOutOfRangeException(nameof(item), "The conversion factor must be positive.");
        if (item.UnitPrice < 0 || item.DiscountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(item), "Amounts cannot be negative.");
        var grossLineAmount = item.Quantity * item.UnitPrice;
        if (item.DiscountAmount > grossLineAmount)
            throw new ArgumentException("Discount cannot exceed gross line amount.", nameof(item));
        if (item.WeightSource is { } source && !Enum.IsDefined(source))
            throw new ArgumentOutOfRangeException(nameof(item), "The weight source is unknown.");
        if ((item.WeightSource == SalesInvoices.WeightSource.Manual) != item.ManualWeightEnteredByEmployeeId.HasValue)
            throw new ArgumentException("A manual weight actor is required exactly when the weight source is manual.", nameof(item));
        if (item.ManualWeightEnteredByEmployeeId == Guid.Empty)
            throw new ArgumentException("Manual weight actor cannot be empty.", nameof(item));

        EnsureText(item.Sku, 60);
        EnsureText(item.ProductName.Arabic, 200);
        EnsureText(item.ProductName.English, 200);
        EnsureText(item.UnitName.Arabic, 80);
        EnsureText(item.UnitName.English, 80);
        EnsureText(item.UnitCode, 30);

        return new SalesInvoiceLine
        {
            SalesInvoiceId = salesInvoiceId,
            LineNumber = lineNumber,
            ProductId = item.ProductId,
            ProductUnitId = item.ProductUnitId,
            Sku = item.Sku.Trim(),
            ProductName = item.ProductName,
            UnitName = item.UnitName,
            UnitCode = item.UnitCode.Trim(),
            Quantity = item.Quantity,
            BaseQuantity = item.Quantity * item.ConversionFactor,
            ConversionFactorSnapshot = item.ConversionFactor,
            UnitPrice = item.UnitPrice,
            GrossLineAmount = grossLineAmount,
            DiscountAmount = item.DiscountAmount,
            NetLineAmount = grossLineAmount - item.DiscountAmount,
            WeightSource = item.WeightSource,
            ManualWeightEnteredByEmployeeId = item.ManualWeightEnteredByEmployeeId
        };
    }

    private static void EnsureIdentity(Guid value, string name)
    {
        if (value == Guid.Empty) throw new ArgumentException("Identifier cannot be empty.", name);
    }

    private static void EnsureText(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new ArgumentException($"Value is required and cannot exceed {maxLength} characters.", nameof(value));
    }
}
