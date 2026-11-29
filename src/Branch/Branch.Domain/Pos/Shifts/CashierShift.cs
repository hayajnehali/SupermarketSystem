using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Shifts;

/// <summary>
/// يمثل وردية كاشير واحدة على جهاز POS محدد؛ يدير دورة حياة الوردية ويربطها بتسوية درج النقد عند الإغلاق.
/// منع فتح ورديتين نشطتين للكاشير نفسه يُفرض لاحقاً بفهرس SQL Server فريد مفلتر داخل قاعدة الفرع.
/// </summary>
public sealed class CashierShift : AggregateRoot
{
    private CashierShift()
    {
    }

    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public CashierShiftStatus Status { get; private set; }
    public DateTime OpenedAtUtc { get; private set; }
    public decimal OpeningCashAmount { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public Guid? ClosedByEmployeeId { get; private set; }
    public Guid CreatedOperationId { get; private set; }
    public CashDrawerReconciliation? Reconciliation { get; private set; }

    /// <summary>
    /// يفتح وردية على جهاز POS محدد مع حفظ الموظف ورصيد النقد الافتتاحي ومفتاح منع تكرار أمر الفتح.
    /// </summary>
    public static CashierShift Open(
        Guid cashierEmployeeId,
        Guid posDeviceId,
        DateTime openedAtUtc,
        decimal openingCashAmount,
        Guid createdOperationId)
    {
        EnsureIdentity(cashierEmployeeId, nameof(cashierEmployeeId));
        EnsureIdentity(posDeviceId, nameof(posDeviceId));
        EnsureIdentity(createdOperationId, nameof(createdOperationId));
        EnsureUtc(openedAtUtc, nameof(openedAtUtc));

        if (openingCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(openingCashAmount), "Opening cash amount cannot be negative.");

        return new CashierShift
        {
            CashierEmployeeId = cashierEmployeeId,
            PosDeviceId = posDeviceId,
            OpenedAtUtc = openedAtUtc,
            OpeningCashAmount = openingCashAmount,
            CreatedOperationId = createdOperationId,
            Status = CashierShiftStatus.Open
        };
    }

    /// <summary>
    /// ينقل الوردية المفتوحة إلى حالة Closing لإيقاف عمليات البيع قبل عدّ النقد وإتمام التسوية.
    /// </summary>
    public void BeginClosing()
    {
        EnsureStatus(CashierShiftStatus.Open);
        Status = CashierShiftStatus.Closing;
    }

    /// <summary>
    /// يغلق الوردية بعد تمرير الرصيد المتوقع المحسوب من سجل حركات الدرج والرصيد المعدود فعلياً؛
    /// ينشئ تسوية غير قابلة للتعديل ويحفظ سبب أي فرق.
    /// </summary>
    public void CompleteClosing(
        Guid closedByEmployeeId,
        DateTime closedAtUtc,
        decimal expectedCashAmount,
        decimal countedCashAmount,
        string? differenceReason = null)
    {
        EnsureStatus(CashierShiftStatus.Closing);
        EnsureIdentity(closedByEmployeeId, nameof(closedByEmployeeId));
        EnsureUtc(closedAtUtc, nameof(closedAtUtc));

        if (closedAtUtc < OpenedAtUtc)
            throw new ArgumentException("Shift close time cannot be earlier than its opening time.", nameof(closedAtUtc));
        if (expectedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedCashAmount));
        if (countedCashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(countedCashAmount));

        var difference = countedCashAmount - expectedCashAmount;
        if (difference != 0 && string.IsNullOrWhiteSpace(differenceReason))
            throw new ArgumentException("A reason is required when the counted cash differs from expected cash.", nameof(differenceReason));
        if (differenceReason is { Length: > 1000 })
            throw new ArgumentOutOfRangeException(nameof(differenceReason));

        Reconciliation = CashDrawerReconciliation.Create(
            Id,
            expectedCashAmount,
            countedCashAmount,
            closedByEmployeeId,
            closedAtUtc,
            differenceReason);

        ClosedByEmployeeId = closedByEmployeeId;
        ClosedAtUtc = closedAtUtc;
        Status = CashierShiftStatus.Closed;
    }

    private void EnsureStatus(CashierShiftStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Cashier shift must be in {expected} status to perform this operation.");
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
