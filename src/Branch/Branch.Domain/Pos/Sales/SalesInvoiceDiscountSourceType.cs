namespace Branch.Domain.Pos.Sales;

/// <summary>
/// يحدد مصدر الخصم المسجل على فاتورة POS وفق أكواد TD-20.
/// </summary>
public enum SalesInvoiceDiscountSourceType : byte
{
    ProductPromotion = 1,
    BasketPromotion = 2,
    Coupon = 3
}
