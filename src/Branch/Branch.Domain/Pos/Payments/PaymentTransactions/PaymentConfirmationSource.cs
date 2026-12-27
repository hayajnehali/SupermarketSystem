namespace Branch.Domain.Pos.Payments.PaymentTransactions;

/// <summary>
/// يحدد مصدر تأكيد معاملة الدفع في قاعدة الفرع؛ نتيجة POS الإلكترونية المستقلة يؤكدها الكاشير ولا تُعرض كتحقق آلي من البنك.
/// </summary>
public enum PaymentConfirmationSource : byte
{
    CashierRecorded = 1
}
