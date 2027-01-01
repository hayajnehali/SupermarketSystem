using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يمثل تخصيص جزء من دفعة مؤكدة إلى فاتورة POS؛ يحتفظ بالمبلغ وطريقة الدفع وحالة التخصيص ومفتاح العملية.
/// </summary>
public sealed class SalePaymentAllocation : EntityBase
{
    private SalePaymentAllocation()
    {
    }

    public Guid SalesInvoiceId { get; private set; }
    public Guid PaymentTransactionId { get; private set; }
    public Guid PaymentMethodId { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public SalePaymentAllocationStatus Status { get; private set; }
    public DateTime AllocatedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }

    /// <summary>
    /// ينشئ تخصيصاً إيجابياً مرتبطاً بمعاملة دفع مؤكدة تخص الفاتورة نفسها.
    /// </summary>
    internal static SalePaymentAllocation Create(
        Guid salesInvoiceId,
        Guid paymentTransactionId,
        Guid paymentMethodId,
        decimal amount,
        DateTime allocatedAtUtc,
        Guid operationId)
    {
        if (salesInvoiceId == Guid.Empty) throw new ArgumentException("Invoice identity cannot be empty.");
        if (paymentTransactionId == Guid.Empty) throw new ArgumentException("Payment transaction identity cannot be empty.");
        if (paymentMethodId == Guid.Empty) throw new ArgumentException("Payment method identity cannot be empty.");
        if (operationId == Guid.Empty) throw new ArgumentException("Operation identity cannot be empty.");
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (allocatedAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.");
        return new SalePaymentAllocation
        {
            SalesInvoiceId = salesInvoiceId,
            PaymentTransactionId = paymentTransactionId,
            PaymentMethodId = paymentMethodId,
            AllocatedAmount = amount,
            Status = SalePaymentAllocationStatus.Confirmed,
            AllocatedAtUtc = allocatedAtUtc,
            OperationId = operationId
        };
    }
}

/// <summary>
/// يحدد حالة تخصيص دفعة الفاتورة مع تثبيت القيم الرقمية المتوافقة مع مخطط POS.
/// </summary>
public enum SalePaymentAllocationStatus : byte
{
    Pending = 1,
    Confirmed = 2,
    Failed = 3,
    Reversed = 4
}
