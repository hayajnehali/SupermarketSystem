using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يمثل حدثاً مالياً ثابتاً في درج وردية الكاشير؛ لا يوفّر أي عملية تعديل أو حذف بعد التسجيل.
/// تُسجل المبالغ موجبة دائماً، ويحدد نوع الحركة ما إذا كانت تزيد النقد أو تنقصه.
/// </summary>
public sealed class CashDrawerTransaction : EntityBase
{
    private CashDrawerTransaction()
    {
    }

    public Guid CashierShiftId { get; private set; }
    public CashDrawerTransactionType TransactionType { get; private set; }
    public decimal Amount { get; private set; }
    public string? SourceTransactionType { get; private set; }
    public Guid? SourceTransactionId { get; private set; }
    public Guid RecordedByEmployeeId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public string? Reason { get; private set; }
    public Guid OperationId { get; private set; }

    /// <summary>
    /// ينشئ حركة درج بعد التحقق من المبلغ والمصدر والموظف والوقت ومفتاح منع التكرار.
    /// </summary>
    internal static CashDrawerTransaction Create(
        Guid cashierShiftId,
        CashDrawerTransactionType transactionType,
        decimal amount,
        string? sourceTransactionType,
        Guid? sourceTransactionId,
        Guid recordedByEmployeeId,
        DateTime recordedAtUtc,
        string? reason,
        Guid operationId)
    {
        EnsureIdentity(cashierShiftId, nameof(cashierShiftId));
        EnsureIdentity(recordedByEmployeeId, nameof(recordedByEmployeeId));
        EnsureIdentity(operationId, nameof(operationId));

        if (!Enum.IsDefined(transactionType) || transactionType == CashDrawerTransactionType.OpeningFloat)
            throw new ArgumentOutOfRangeException(nameof(transactionType), "Opening float is created only when the shift opens.");
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Drawer transaction amount must be positive.");
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));

        if (sourceTransactionType is { Length: > 80 })
            throw new ArgumentOutOfRangeException(nameof(sourceTransactionType));
        if (sourceTransactionType is not null && sourceTransactionType is not ("Invoice" or "Refund" or "Other"))
            throw new ArgumentException("Source transaction type must be Invoice, Refund, or Other.", nameof(sourceTransactionType));
        if (sourceTransactionId == Guid.Empty)
            throw new ArgumentException("Source transaction ID cannot be empty.", nameof(sourceTransactionId));
        if ((sourceTransactionType is null) != (sourceTransactionId is null))
            throw new ArgumentException("Source transaction type and ID must be provided together.");
        if (reason is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(reason));

        if (transactionType == CashDrawerTransactionType.CashSale &&
            (!string.Equals(sourceTransactionType, "Invoice", StringComparison.Ordinal) || sourceTransactionId is null))
            throw new ArgumentException("A cash sale must reference its originating invoice.", nameof(sourceTransactionId));

        if (transactionType == CashDrawerTransactionType.CashRefund &&
            (!string.Equals(sourceTransactionType, "Refund", StringComparison.Ordinal) || sourceTransactionId is null))
            throw new ArgumentException("A cash refund must reference its originating refund.", nameof(sourceTransactionId));

        if (transactionType is CashDrawerTransactionType.CashIn
            or CashDrawerTransactionType.CashOut
            or CashDrawerTransactionType.ApprovedAdjustment
            && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A reason is required for manual drawer movements and approved adjustments.", nameof(reason));

        return new CashDrawerTransaction
        {
            CashierShiftId = cashierShiftId,
            TransactionType = transactionType,
            Amount = amount,
            SourceTransactionType = sourceTransactionType,
            SourceTransactionId = sourceTransactionId,
            RecordedByEmployeeId = recordedByEmployeeId,
            RecordedAtUtc = recordedAtUtc,
            Reason = reason,
            OperationId = operationId
        };
    }

    /// <summary>
    /// ينشئ حركة رصيد افتتاحي تلقائياً عند فتح الوردية إذا كان المبلغ الافتتاحي أكبر من صفر.
    /// </summary>
    internal static CashDrawerTransaction CreateOpeningFloat(
        Guid cashierShiftId,
        decimal amount,
        Guid recordedByEmployeeId,
        DateTime recordedAtUtc,
        Guid operationId)
    {
        EnsureIdentity(cashierShiftId, nameof(cashierShiftId));
        EnsureIdentity(recordedByEmployeeId, nameof(recordedByEmployeeId));
        EnsureIdentity(operationId, nameof(operationId));
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));

        return new CashDrawerTransaction
        {
            CashierShiftId = cashierShiftId,
            TransactionType = CashDrawerTransactionType.OpeningFloat,
            Amount = amount,
            RecordedByEmployeeId = recordedByEmployeeId,
            RecordedAtUtc = recordedAtUtc,
            OperationId = operationId
        };
    }

    /// <summary>
    /// يعيد أثر الحركة على النقد المتوقع؛ البيع والإيداع والتعديل المعتمد زيادة، والاسترداد والسحب نقصان.
    /// </summary>
    internal decimal GetCashImpact()
        => TransactionType switch
        {
            CashDrawerTransactionType.OpeningFloat
                or CashDrawerTransactionType.CashSale
                or CashDrawerTransactionType.CashIn
                or CashDrawerTransactionType.ApprovedAdjustment => Amount,
            CashDrawerTransactionType.CashRefund
                or CashDrawerTransactionType.CashOut => -Amount,
            _ => throw new InvalidOperationException("Unsupported cash drawer transaction type.")
        };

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
