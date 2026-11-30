using System.Collections.ObjectModel;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// جذر تجميع سلة POS معلّقة محلياً؛ يحتفظ ببنودها وينظم استئنافها أو إلغاءها دون إنشاء فاتورة أو حجز مخزون أو تخصيص دفعة.
/// إعادة تسعير البنود والتحقق من الأسعار والعروض الحالية وتأكيد الكاشير مسؤولية طبقة Application عند الاستئناف.
/// </summary>
public sealed class SuspendedSale : AggregateRoot
{
    private readonly List<SuspendedSaleLine> _lines = [];

    private SuspendedSale()
    {
    }

    public Guid CashierShiftId { get; private set; }
    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public SuspendedSaleStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime SuspendedAtUtc { get; private set; }
    public DateTime? ResumedAtUtc { get; private set; }
    public IReadOnlyCollection<SuspendedSaleLine> Lines => new ReadOnlyCollection<SuspendedSaleLine>(_lines);

    /// <summary>
    /// ينشئ سلة معلّقة مرتبطة بالوردية والكاشير والجهاز اللذين أنشآها.
    /// </summary>
    public static SuspendedSale Create(
        Guid cashierShiftId,
        Guid cashierEmployeeId,
        Guid posDeviceId,
        DateTime createdAtUtc,
        DateTime suspendedAtUtc)
    {
        EnsureIdentity(cashierShiftId, nameof(cashierShiftId));
        EnsureIdentity(cashierEmployeeId, nameof(cashierEmployeeId));
        EnsureIdentity(posDeviceId, nameof(posDeviceId));
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        EnsureUtc(suspendedAtUtc, nameof(suspendedAtUtc));

        if (suspendedAtUtc < createdAtUtc)
            throw new ArgumentException("Suspension time cannot precede creation time.", nameof(suspendedAtUtc));

        return new SuspendedSale
        {
            CashierShiftId = cashierShiftId,
            CashierEmployeeId = cashierEmployeeId,
            PosDeviceId = posDeviceId,
            CreatedAtUtc = createdAtUtc,
            SuspendedAtUtc = suspendedAtUtc,
            Status = SuspendedSaleStatus.Suspended
        };
    }

    /// <summary>
    /// يضيف بنداً إلى السلة ما دامت معلّقة؛ السعر المحفوظ للعرض فقط ويعاد احتساب السعر عند الاستئناف.
    /// </summary>
    public SuspendedSaleLine AddLine(
        Guid productId,
        Guid productUnitId,
        decimal quantity,
        DateTime addedAtUtc,
        decimal? lastDisplayedUnitPrice = null)
    {
        EnsureSuspended();
        EnsureUtc(addedAtUtc, nameof(addedAtUtc));

        if (addedAtUtc < SuspendedAtUtc)
            throw new ArgumentException("A suspended sale line cannot be added before the sale was suspended.", nameof(addedAtUtc));

        var line = SuspendedSaleLine.Create(
            productId, productUnitId, quantity, lastDisplayedUnitPrice, addedAtUtc);
        _lines.Add(line);
        return line;
    }

    /// <summary>
    /// يستأنف السلة المعلّقة؛ لا يعتمد الأسعار المخزنة ولا ينشئ فاتورة أو أثراً مالياً أو مخزونياً.
    /// </summary>
    public void Resume(DateTime resumedAtUtc)
    {
        EnsureSuspended();
        EnsureUtc(resumedAtUtc, nameof(resumedAtUtc));

        if (resumedAtUtc < SuspendedAtUtc)
            throw new ArgumentException("Resume time cannot precede suspension time.", nameof(resumedAtUtc));

        ResumedAtUtc = resumedAtUtc;
        Status = SuspendedSaleStatus.Resumed;
    }

    /// <summary>
    /// يلغي السلة المعلّقة؛ لا يمكن إلغاء سلة سبق استئنافها أو إلغاؤها.
    /// </summary>
    public void Cancel()
    {
        EnsureSuspended();
        Status = SuspendedSaleStatus.Cancelled;
    }

    private void EnsureSuspended()
    {
        if (Status != SuspendedSaleStatus.Suspended)
            throw new InvalidOperationException("Only a suspended sale can be modified, resumed, or cancelled.");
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
