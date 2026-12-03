using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// يمثل بنداً في سجل مرتجع ويحفظ مرجع بند البيع الأصلي ولقطة السعر والخصم وقيمة الجزء المرتجع.
/// لا يغير بند الفاتورة الأصلية ولا ينفذ استرداداً مالياً أو حركة مخزون.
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
    public decimal OriginalDiscountSnapshot { get; private set; }
    public decimal EligibleRefundAmount { get; private set; }

    /// <summary>
    /// ينشئ لقطة الجزء المرتجع اعتماداً على بيانات بند الفاتورة المكتملة، مع توزيع خصم البيع بنسبة الكمية المرتجعة.
    /// </summary>
    internal static SalesReturnLine Create(
        SalesInvoiceLine originalLine,
        decimal returnedQuantity,
        decimal previouslyReturnedQuantity)
    {
        ArgumentNullException.ThrowIfNull(originalLine);
        if (returnedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(returnedQuantity), "Returned quantity must be positive.");
        if (previouslyReturnedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(previouslyReturnedQuantity), "Previously returned quantity cannot be negative.");
        if (previouslyReturnedQuantity + returnedQuantity > originalLine.Quantity)
            throw new ArgumentOutOfRangeException(nameof(returnedQuantity), "Cumulative returned quantity cannot exceed the original sold quantity.");

        // Allocate discount by cumulative returned quantity so partial returns reconcile exactly.
        var previousCumulativeDiscount = Math.Round(
            originalLine.DiscountAmount * previouslyReturnedQuantity / originalLine.Quantity,
            3,
            MidpointRounding.AwayFromZero);
        var currentCumulativeDiscount = Math.Round(
            originalLine.DiscountAmount * (previouslyReturnedQuantity + returnedQuantity) / originalLine.Quantity,
            3,
            MidpointRounding.AwayFromZero);
        var discountSnapshot = currentCumulativeDiscount - previousCumulativeDiscount;
        var grossReturnedAmount = originalLine.UnitPrice * returnedQuantity;
        var eligibleRefundAmount = Math.Round(
            grossReturnedAmount - discountSnapshot,
            3,
            MidpointRounding.AwayFromZero);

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
