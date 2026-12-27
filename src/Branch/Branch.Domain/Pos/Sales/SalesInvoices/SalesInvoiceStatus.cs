namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يحدد دورة حياة فاتورة نقطة البيع من المسودة إلى الإكمال أو الإلغاء التعويضي.
/// </summary>
public enum SalesInvoiceStatus : byte
{
    Draft = 1,
    Completed = 2,
    Cancelled = 3
}
