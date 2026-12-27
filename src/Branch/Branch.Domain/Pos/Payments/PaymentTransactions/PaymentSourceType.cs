namespace Branch.Domain.Pos.Payments.PaymentTransactions;

/// <summary>
/// يحدد نوع المصدر المرتبط بمعاملة الدفع؛ يقتصر هذا السياق في Branch Domain على فاتورة نقطة البيع.
/// </summary>
public enum PaymentSourceType : byte
{
    PosInvoice = 1
}
