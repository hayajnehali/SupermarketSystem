using System.Collections.ObjectModel;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// جذر تجميع سجل مرتجع POS مرتبط بفاتورة بيع مكتملة؛ يحفظ البنود المرجعة دون تعديل الفاتورة الأصلية.
/// تسجيل المرتجع مستقل عن تنفيذ الاسترداد المالي وإعادة المخزون، وهما عمليتان خارج هذا التجميع.
/// </summary>
public sealed class SalesReturn : AggregateRoot
{
    private readonly List<SalesReturnLine> _lines = [];

    private SalesReturn()
    {
    }

    public string ReturnReference { get; private set; } = null!;
    public Guid OriginalSalesInvoiceId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public SalesReturnStatus Status { get; private set; }
    public Guid RecordedByEmployeeId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public string Reason { get; private set; } = null!;
    public IReadOnlyCollection<SalesReturnLine> Lines => new ReadOnlyCollection<SalesReturnLine>(_lines);

    /// <summary>
    /// ينشئ سجل مرتجع عادياً لفاتورة مكتملة؛ لا ينشئ فاتورة جديدة ولا يخصص رقماً من InvoiceSequences.
    /// </summary>
    public static SalesReturn Create(
        string returnReference,
        SalesInvoice originalInvoice,
        Guid recordedByEmployeeId,
        DateTime recordedAtUtc,
        string reason)
    {
        ArgumentNullException.ThrowIfNull(originalInvoice);
        if (originalInvoice.Status != SalesInvoiceStatus.Completed || originalInvoice.CompletedAtUtc is null)
            throw new InvalidOperationException("A return must reference a completed original sales invoice.");

        if (string.IsNullOrWhiteSpace(returnReference) || returnReference.Trim().Length > 50)
            throw new ArgumentException("Return reference is required and cannot exceed 50 characters.", nameof(returnReference));
        EnsureIdentity(recordedByEmployeeId, nameof(recordedByEmployeeId));
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));
        if (recordedAtUtc < originalInvoice.CompletedAtUtc.Value)
            throw new ArgumentException("Return recording cannot precede original invoice completion.", nameof(recordedAtUtc));
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            throw new ArgumentException("Return reason is required and cannot exceed 1000 characters.", nameof(reason));

        return new SalesReturn
        {
            ReturnReference = returnReference.Trim(),
            OriginalSalesInvoiceId = originalInvoice.Id,
            CustomerId = originalInvoice.CustomerId,
            Status = SalesReturnStatus.Requested,
            RecordedByEmployeeId = recordedByEmployeeId,
            RecordedAtUtc = recordedAtUtc,
            Reason = reason.Trim()
        };
    }

    /// <summary>
    /// يضيف كمية مرتجعة من بند الفاتورة الأصلية بعد التحقق من هوية الفاتورة والكمية المتبقية القابلة للإرجاع.
    /// تُمرر الكمية المرتجعة سابقاً من طبقة Application بعد جمع المرتجعات السابقة لنفس بند البيع.
    /// </summary>
    public SalesReturnLine AddLine(
        SalesInvoice originalInvoice,
        Guid originalSalesInvoiceLineId,
        decimal returnedQuantity,
        decimal previouslyReturnedQuantity)
    {
        EnsureRequested();
        ArgumentNullException.ThrowIfNull(originalInvoice);
        if (originalInvoice.Id != OriginalSalesInvoiceId ||
            originalInvoice.Status != SalesInvoiceStatus.Completed)
            throw new ArgumentException("The supplied invoice must be this return's completed original invoice.", nameof(originalInvoice));
        if (originalSalesInvoiceLineId == Guid.Empty)
            throw new ArgumentException("Original invoice line identity cannot be empty.", nameof(originalSalesInvoiceLineId));
        if (previouslyReturnedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(previouslyReturnedQuantity), "Previously returned quantity cannot be negative.");

        var originalLine = originalInvoice.Lines.SingleOrDefault(x => x.Id == originalSalesInvoiceLineId)
            ?? throw new ArgumentException("The original invoice line was not found on the supplied invoice.", nameof(originalSalesInvoiceLineId));

        if (_lines.Any(x => x.OriginalSalesInvoiceLineId == originalSalesInvoiceLineId))
            throw new InvalidOperationException("An original invoice line can appear only once in a return record.");

        if (previouslyReturnedQuantity + returnedQuantity > originalLine.Quantity)
            throw new ArgumentOutOfRangeException(nameof(returnedQuantity), "Cumulative returned quantity cannot exceed the original sold quantity.");

        var savedBasketAllocations = originalInvoice.DiscountLineAllocations
            .Where(x => x.SalesInvoiceLineId == originalLine.Id)
            .ToArray();
        var line = SalesReturnLine.Create(
            originalLine, savedBasketAllocations, returnedQuantity, previouslyReturnedQuantity);
        _lines.Add(line);
        return line;
    }

    /// <summary>
    /// يرسل سجل المرتجع ذي البنود إلى مرحلة الفحص؛ لا يعني ذلك قبول البضائع أو رد المبلغ أو إعادة المخزون.
    /// </summary>
    public void SubmitForInspection()
    {
        EnsureRequested();
        if (_lines.Count == 0)
            throw new InvalidOperationException("A return must contain at least one line before inspection.");
        Status = SalesReturnStatus.PendingInspection;
    }

    private void EnsureRequested()
    {
        if (Status != SalesReturnStatus.Requested)
            throw new InvalidOperationException("Only a requested return can be modified or submitted for inspection.");
    }

    private static void EnsureIdentity(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", name);
    }

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", name);
    }
}
