using Branch.Domain.Pos.Sales.SalesInvoices;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesReturns;

/// <summary>
/// يمثل بنداً في سجل مرتجع ويحفظ مرجع بند البيع الأصلي ولقطة السعر والخصم والقيمة المعترف بها للجزء المرتجع.
/// لا يغير بند الفاتورة الأصلية؛ والقيمة المحسوبة هنا ليست مبلغاً نقدياً مصروفاً ولا قيمة مخزون معاد.
/// </summary>
public sealed class SalesReturnLine : EntityBase
{
    private SalesReturnLine()
    {
    }

    public Guid OriginalSalesInvoiceLineId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal ReturnedQuantity { get; private set; }
    public decimal OriginalUnitPriceSnapshot { get; private set; }
    /// <summary>الخصم التراكمي المنسوب إلى الكمية المرتجعة، شاملاً خصم البند وحصص خصومات السلة المحفوظة.</summary>
    public decimal OriginalDiscountSnapshot { get; private set; }

    /// <summary>
    /// القيمة المنسوبة إلى الجزء المرتجع من سعر وخصم البيع الأصلي؛ لا تثبت تنفيذ Refund ولا تحدد Restock Value.
    /// الاسم محفوظ لمطابقة عقد TD-20 الفيزيائي المعتمد.
    /// </summary>
    public decimal EligibleRefundAmount { get; private set; }

    /// <summary>
    /// ينشئ القيمة المنسوبة للجزء المرتجع اعتماداً على بيانات بند الفاتورة المكتملة، مع توزيع خصم البيع تراكمياً.
    /// لا ينشئ هذا الأسلوب RefundExecution ولا يحسب قيمة المخزون المقبول لإعادة التخزين.
    /// </summary>
    internal static SalesReturnLine Create(
        SalesInvoiceLine originalLine,
        IReadOnlyCollection<SalesInvoiceDiscountLineAllocation> basketDiscountAllocations,
        decimal returnedQuantity,
        decimal previouslyReturnedQuantity)
    {
        ArgumentNullException.ThrowIfNull(originalLine);
        ArgumentNullException.ThrowIfNull(basketDiscountAllocations);
        if (basketDiscountAllocations.Any(x => x.SalesInvoiceLineId != originalLine.Id))
            throw new ArgumentException("Basket discount allocations must belong to the original invoice line.", nameof(basketDiscountAllocations));
        if (returnedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(returnedQuantity), "Returned quantity must be positive.");
        if (previouslyReturnedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(previouslyReturnedQuantity), "Previously returned quantity cannot be negative.");
        if (previouslyReturnedQuantity + returnedQuantity > originalLine.Quantity)
            throw new ArgumentOutOfRangeException(nameof(returnedQuantity), "Cumulative returned quantity cannot exceed the original sold quantity.");

        // Use the original line discount plus immutable basket allocations; never recalculate promotions.
        var totalOriginalDiscount = originalLine.DiscountAmount + basketDiscountAllocations.Sum(x => x.AllocatedAmount);
        var previousCumulativeDiscount = Math.Round(
            totalOriginalDiscount * previouslyReturnedQuantity / originalLine.Quantity,
            3,
            MidpointRounding.AwayFromZero);
        var currentCumulativeDiscount = Math.Round(
            totalOriginalDiscount * (previouslyReturnedQuantity + returnedQuantity) / originalLine.Quantity,
            3,
            MidpointRounding.AwayFromZero);
        var discountSnapshot = currentCumulativeDiscount - previousCumulativeDiscount;
        var grossReturnedAmount = originalLine.UnitPrice * returnedQuantity;
        var eligibleRefundAmount = grossReturnedAmount - discountSnapshot;

        return new SalesReturnLine
        {
            OriginalSalesInvoiceLineId = originalLine.Id,
            ProductId = originalLine.ProductId,
            ProductUnitId = originalLine.ProductUnitId,
            ReturnedQuantity = returnedQuantity,
            OriginalUnitPriceSnapshot = originalLine.UnitPrice,
            OriginalDiscountSnapshot = discountSnapshot,
            EligibleRefundAmount = eligibleRefundAmount
        };
    }
}
