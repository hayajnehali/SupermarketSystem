using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Payments;

/// <summary>
/// يمثل معاملة دفع واحدة صادرة عن فاتورة POS في قاعدة الفرع؛ يحتفظ بنتيجة الدفع وتأكيد الكاشير ومفتاح منع التكرار،
/// ولا يتصل بمزود دفع أو جهاز البنك ولا يدّعي التحقق الآلي من نتيجة جهاز البنك المستقل.
/// </summary>
public sealed class PaymentTransaction : AggregateRoot
{
    private PaymentTransaction()
    {
    }

    public Guid PaymentMethodId { get; private set; }
    public Guid SourceTransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public PaymentTransactionStatus TransactionStatus { get; private set; }
    public string? ExternalReference { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public DateTime InitiatedAtUtc { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public Guid? ConfirmedByEmployeeId { get; private set; }
    public string? FailureCode { get; private set; }
    public string? FailureDescription { get; private set; }

    /// <summary>
    /// ينشئ معاملة دفع POS محلية مرتبطة بفاتورة وبطريقة دفع معتمدة؛ تبقى غير مؤكدة حتى يسجل الكاشير النتيجة الناجحة.
    /// </summary>
    public static PaymentTransaction InitiatePos(
        Guid paymentMethodId,
        Guid invoiceId,
        decimal amount,
        string currencyCode,
        Guid idempotencyKey,
        DateTime initiatedAtUtc)
    {
        EnsureIdentity(paymentMethodId, nameof(paymentMethodId));
        EnsureIdentity(invoiceId, nameof(invoiceId));
        EnsureIdentity(idempotencyKey, nameof(idempotencyKey));
        EnsureUtc(initiatedAtUtc, nameof(initiatedAtUtc));

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be positive.");

        if (string.IsNullOrWhiteSpace(currencyCode) ||
            currencyCode.Length != 3 ||
            currencyCode.Any(character => character is < 'A' or > 'Z'))
            throw new ArgumentException("Currency code must contain exactly three uppercase ASCII letters.", nameof(currencyCode));

        return new PaymentTransaction
        {
            PaymentMethodId = paymentMethodId,
            SourceTransactionId = invoiceId,
            Amount = amount,
            CurrencyCode = currencyCode,
            TransactionStatus = PaymentTransactionStatus.Initiated,
            IdempotencyKey = idempotencyKey,
            InitiatedAtUtc = initiatedAtUtc
        };
    }

    /// <summary>
    /// ينقل المعاملة إلى Pending عندما يبدأ مسار الدفع ولم تُسجل نتيجة نهائية بعد.
    /// </summary>
    public void MarkPending()
    {
        EnsureNonTerminal();
        if (TransactionStatus != PaymentTransactionStatus.Initiated)
            throw new InvalidOperationException("Only an initiated payment transaction can become pending.");

        TransactionStatus = PaymentTransactionStatus.Pending;
    }

    /// <summary>
    /// يسجل تأكيد الكاشير لنتيجة الدفع التي شاهدها فعلياً؛ لا يمثل هذا التأكيد تحققاً آلياً من البنك أو مزود الدفع.
    /// </summary>
    public void ConfirmByCashier(Guid employeeId, DateTime confirmedAtUtc, string? externalReference = null)
    {
        EnsureNonTerminal();
        EnsureIdentity(employeeId, nameof(employeeId));
        EnsureUtc(confirmedAtUtc, nameof(confirmedAtUtc));

        if (confirmedAtUtc < InitiatedAtUtc)
            throw new ArgumentException("Confirmation time cannot be earlier than payment initiation.", nameof(confirmedAtUtc));
        if (externalReference is { Length: > 150 })
            throw new ArgumentOutOfRangeException(nameof(externalReference));

        ConfirmedByEmployeeId = employeeId;
        ConfirmedAtUtc = confirmedAtUtc;
        ExternalReference = string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim();
        FailureCode = null;
        FailureDescription = null;
        TransactionStatus = PaymentTransactionStatus.Confirmed;
    }

    /// <summary>
    /// يسجل فشل المعاملة مع رمز ووصف منقحين، دون الاحتفاظ ببيانات بطاقة أو أسرار دفع.
    /// </summary>
    public void Fail(string failureCode, string? failureDescription = null)
    {
        EnsureNonTerminal();

        if (string.IsNullOrWhiteSpace(failureCode) || failureCode.Length > 80)
            throw new ArgumentException("Failure code is required and cannot exceed 80 characters.", nameof(failureCode));
        if (failureDescription is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(failureDescription));

        FailureCode = failureCode.Trim();
        FailureDescription = string.IsNullOrWhiteSpace(failureDescription) ? null : failureDescription.Trim();
        TransactionStatus = PaymentTransactionStatus.Failed;
    }

    /// <summary>
    /// يلغي معاملة لم تصل إلى نتيجة نهائية؛ لا يمكن إلغاء معاملة مؤكدة أو إعادة فتح معاملة نهائية.
    /// </summary>
    public void Cancel()
    {
        EnsureNonTerminal();
        TransactionStatus = PaymentTransactionStatus.Cancelled;
    }

    private void EnsureNonTerminal()
    {
        if (TransactionStatus is PaymentTransactionStatus.Confirmed
            or PaymentTransactionStatus.Failed
            or PaymentTransactionStatus.Cancelled)
            throw new InvalidOperationException("A terminal payment transaction cannot be changed.");
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}
