using Branch.Domain.Pos.Sales.SalesInvoices;
using System.Collections.ObjectModel;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesReturns;

/// <summary>
/// جذر تجميع سجل مرتجع POS مرتبط بفاتورة بيع مكتملة؛ يحفظ البنود المرجعة دون تعديل الفاتورة الأصلية.
/// تسجيل المرتجع مستقل عن تنفيذ الاسترداد المالي وإعادة المخزون، وهما عمليتان خارج هذا التجميع.
/// </summary>
public sealed class SalesReturn : AggregateRoot
{
    private readonly List<SalesReturnLine> _lines = [];
    private readonly List<SalesReturnInspection> _inspections = [];
    private readonly List<SalesReturnDisposition> _dispositions = [];
    private readonly List<SalesReturnBatchAllocation> _batchAllocations = [];
    private readonly List<ExchangeLink> _exchangeLinks = [];

    private SalesReturn()
    {
    }

    public string ReturnReference { get; private set; } = null!;
    public Guid? OriginalSalesInvoiceId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public SalesReturnStatus Status { get; private set; }
    public Guid RecordedByEmployeeId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public string Reason { get; private set; } = null!;
    public IReadOnlyCollection<SalesReturnLine> Lines => new ReadOnlyCollection<SalesReturnLine>(_lines);
    public IReadOnlyCollection<SalesReturnInspection> Inspections => _inspections.AsReadOnly();
    public IReadOnlyCollection<SalesReturnDisposition> Dispositions => _dispositions.AsReadOnly();
    public IReadOnlyCollection<SalesReturnBatchAllocation> BatchAllocations => _batchAllocations.AsReadOnly();
    public IReadOnlyCollection<ExchangeLink> ExchangeLinks => _exchangeLinks.AsReadOnly();
    public Guid? CentralExceptionDecisionId { get; private set; }
    public bool? IsExceptionApproved { get; private set; }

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

    public static SalesReturn CreateException(string returnReference, Guid customerId, Guid recordedByEmployeeId, DateTime recordedAtUtc, string reason)
    {
        if (string.IsNullOrWhiteSpace(returnReference) || returnReference.Trim().Length > 50) throw new ArgumentException("Return reference is required and cannot exceed 50 characters.", nameof(returnReference));
        if (customerId == Guid.Empty) throw new ArgumentException("Optional customer identity cannot be empty.", nameof(customerId)); EnsureIdentity(recordedByEmployeeId, nameof(recordedByEmployeeId)); EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) throw new ArgumentException("Exception return reason is required and bounded.", nameof(reason));
        return new SalesReturn { ReturnReference = returnReference.Trim(), CustomerId = customerId, Status = SalesReturnStatus.Requested, RecordedByEmployeeId = recordedByEmployeeId, RecordedAtUtc = recordedAtUtc, Reason = reason.Trim() };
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

    public SalesReturnInspection InspectLine(Guid lineId, decimal quantity, SalesReturnInspectionOutcome outcome, string? notes, Guid employeeId, DateTime atUtc)
    {
        if (Status != SalesReturnStatus.PendingInspection) throw new InvalidOperationException("Return is not pending inspection.");
        var line = _lines.SingleOrDefault(x => x.Id == lineId) ?? throw new ArgumentException("Return line does not belong to this return.", nameof(lineId));
        if (_inspections.Where(x => x.SalesReturnLineId == lineId).Sum(x => x.InspectedQuantity) + quantity > line.ReturnedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        var inspection = SalesReturnInspection.Create(lineId, quantity, outcome, notes, employeeId, atUtc); _inspections.Add(inspection);
        if (_lines.All(x => _inspections.Where(i => i.SalesReturnLineId == x.Id).Sum(i => i.InspectedQuantity) == x.ReturnedQuantity)) Status = SalesReturnStatus.Inspected;
        return inspection;
    }

    public void AllocateOriginalBatch(Guid returnLineId, SalesInvoiceBatchIssue issue, decimal quantity)
    {
        var line = _lines.SingleOrDefault(x => x.Id == returnLineId) ?? throw new ArgumentException("Return line does not belong to this return.", nameof(returnLineId));
        if (_batchAllocations.Any(x => x.SalesInvoiceBatchIssueId == issue.Id && x.SalesReturnLineId == returnLineId)) throw new InvalidOperationException("An original issue may be allocated once per return line.");
        if (_batchAllocations.Where(x => x.SalesReturnLineId == returnLineId).Sum(x => x.ReturnedQuantity) + quantity > line.ReturnedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        _batchAllocations.Add(SalesReturnBatchAllocation.Create(line, issue, quantity));
    }

    public SalesReturnDisposition RecordDisposition(Guid inspectionId, SalesReturnDispositionType type, decimal quantity, Guid employeeId, DateTime atUtc, Guid? movementId = null, Guid? quarantineId = null, Guid? disposalRequestId = null)
    {
        if (Status is not (SalesReturnStatus.Inspected or SalesReturnStatus.DispositionPending)) throw new InvalidOperationException("Return is not ready for disposition.");
        var inspection = _inspections.SingleOrDefault(x => x.Id == inspectionId) ?? throw new ArgumentException("Inspection does not belong to this return.", nameof(inspectionId));
        if (_dispositions.Where(x => x.SalesReturnLineId == inspection.SalesReturnLineId && x.InspectionId == inspectionId).Sum(x => x.Quantity) + quantity > inspection.InspectedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        var item = SalesReturnDisposition.Create(inspection, type, quantity, employeeId, atUtc, movementId, quarantineId, disposalRequestId); _dispositions.Add(item); Status = SalesReturnStatus.DispositionPending; return item;
    }

    public void ApplyCentralExceptionDecision(bool approved, Guid decisionId)
    {
        if (OriginalSalesInvoiceId.HasValue) throw new InvalidOperationException("Only returns without an original invoice require exception decisions.");
        if (CentralExceptionDecisionId.HasValue) throw new InvalidOperationException("Exception return already has a final decision.");
        if (decisionId == Guid.Empty) throw new ArgumentException("Central decision identity is required.", nameof(decisionId));
        CentralExceptionDecisionId = decisionId; IsExceptionApproved = approved; if (!approved) Status = SalesReturnStatus.Rejected;
    }

    public void CompleteAfterDisposition()
    {
        if (Status != SalesReturnStatus.DispositionPending) throw new InvalidOperationException("Return has no pending inspection dispositions.");
        if (_lines.Any(line => _inspections.Where(x => x.SalesReturnLineId == line.Id).Sum(x => x.InspectedQuantity) != line.ReturnedQuantity))
            throw new InvalidOperationException("Every returned quantity must be inspected before completion.");
        if (_inspections.Any(inspection => _dispositions.Where(x => x.InspectionId == inspection.Id).Sum(x => x.Quantity) != inspection.InspectedQuantity))
            throw new InvalidOperationException("Every inspected quantity must have one final disposition before completion.");
        Status = SalesReturnStatus.Completed;
    }

    public ExchangeLink LinkExchange(SalesInvoice replacement, Guid employeeId, DateTime atUtc, decimal priceDifference)
    {
        ArgumentNullException.ThrowIfNull(replacement); if (replacement.Status != SalesInvoiceStatus.Completed) throw new InvalidOperationException("Replacement invoice must be completed independently.");
        if (Status != SalesReturnStatus.Completed) throw new InvalidOperationException("Return must be completed before linking an exchange.");
        if (_exchangeLinks.Count > 0) throw new InvalidOperationException("Return can link one replacement invoice.");
        var link = ExchangeLink.Create(Id, replacement.Id, atUtc, employeeId, priceDifference); _exchangeLinks.Add(link); return link;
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
