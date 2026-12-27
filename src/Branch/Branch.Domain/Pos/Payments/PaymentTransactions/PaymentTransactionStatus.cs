namespace Branch.Domain.Pos.Payments.PaymentTransactions;

/// <summary>
/// يحدد دورة حياة معاملة الدفع المحلية في نقطة البيع من الإنشاء وحتى التأكيد أو الفشل أو الإلغاء.
/// </summary>
public enum PaymentTransactionStatus : byte
{
    Initiated = 1,
    Pending = 2,
    Confirmed = 3,
    Failed = 4,
    Cancelled = 5
}
