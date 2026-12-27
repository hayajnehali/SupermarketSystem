namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يحدد مصدر الخصم المحفوظ في سجل خصومات فاتورة POS، وفق DiscountSourceType في TD-20 وTD-34.
/// </summary>
public enum DiscountSourceType : byte
{
    ProductPromotion = 1,
    BasketPromotion = 2,
    Coupon = 3
}
