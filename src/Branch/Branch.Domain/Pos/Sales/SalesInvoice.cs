using System.Collections.ObjectModel;
using Supermarket.Domain.Shared.Entities;
using Branch.Domain.Pos.Payments;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// جذر تجميع فاتورة POS المحلية؛ يدير لقطات بنود البيع وتخصيصات الدفعات وانتقال الفاتورة من المسودة إلى الإكمال.
/// لا ينفذ حجز المخزون أو تخصيص أرقام SQL أو المعاملة الذرية متعددة الجداول؛ تتولاها طبقة Application/Infrastructure.
/// </summary>
public sealed class SalesInvoice : AggregateRoot
{
    private readonly List<SalesInvoiceLine> _lines = [];
    private readonly List<SalePaymentAllocation> _paymentAllocations = [];
    private readonly List<SalesInvoiceDiscount> _discounts = [];
    private readonly List<SalesInvoiceDiscountLineAllocation> _discountLineAllocations = [];
    private readonly List<SalesInvoiceBatchIssue> _batchIssues = [];
    private readonly List<CompositeSaleComponentIssue> _componentIssues = [];
    private readonly List<InvoicePrintRecord> _printRecords = [];

    private SalesInvoice()
    {
    }

    public string InvoiceNumber { get; private set; } = null!;
    public int SequenceYear { get; private set; }
    public long SequenceNumber { get; private set; }
    public Guid CashierShiftId { get; private set; }
    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public SalesInvoiceStatus Status { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal SubtotalAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal FinalAmount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public Guid? CancelledByEmployeeId { get; private set; }
    public string? CancellationReason { get; private set; }
    public Guid OperationId { get; private set; }
    public IReadOnlyCollection<SalesInvoiceLine> Lines => new ReadOnlyCollection<SalesInvoiceLine>(_lines);
    public IReadOnlyCollection<SalePaymentAllocation> PaymentAllocations => new ReadOnlyCollection<SalePaymentAllocation>(_paymentAllocations);
    public IReadOnlyCollection<SalesInvoiceDiscount> Discounts => new ReadOnlyCollection<SalesInvoiceDiscount>(_discounts);
    public IReadOnlyCollection<SalesInvoiceDiscountLineAllocation> DiscountLineAllocations => new ReadOnlyCollection<SalesInvoiceDiscountLineAllocation>(_discountLineAllocations);
    public IReadOnlyCollection<SalesInvoiceBatchIssue> BatchIssues => _batchIssues.AsReadOnly();
    public IReadOnlyCollection<CompositeSaleComponentIssue> ComponentIssues => _componentIssues.AsReadOnly();
    public IReadOnlyCollection<InvoicePrintRecord> PrintRecords => _printRecords.AsReadOnly();

    /// <summary>
    /// ينشئ مسودة فاتورة مرتبطة بالوردية والكاشير والجهاز؛ لا يستهلك رقم فاتورة قبل إتمام البيع.
    /// </summary>
    public static SalesInvoice CreateDraft(
        Guid cashierShiftId,
        Guid cashierEmployeeId,
        Guid posDeviceId,
        Guid? customerId,
        DateTime createdAtUtc,
        Guid operationId)
    {
        EnsureIdentity(cashierShiftId, nameof(cashierShiftId));
        EnsureIdentity(cashierEmployeeId, nameof(cashierEmployeeId));
        EnsureIdentity(posDeviceId, nameof(posDeviceId));
        if (customerId == Guid.Empty) throw new ArgumentException("Customer identity cannot be empty.", nameof(customerId));
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        EnsureIdentity(operationId, nameof(operationId));

        return new SalesInvoice
        {
            Status = SalesInvoiceStatus.Draft,
            CashierShiftId = cashierShiftId,
            CashierEmployeeId = cashierEmployeeId,
            PosDeviceId = posDeviceId,
            CustomerId = customerId,
            CreatedAtUtc = createdAtUtc,
            OperationId = operationId,
            CurrencyCode = "JOD"
        };
    }

    /// <summary>
    /// يضيف لقطة بند إلى المسودة ويعيد حساب الإجماليات من القيم المحفوظة دون الرجوع إلى الكتالوج الحالي.
    /// </summary>
    public void AddLine(
        Guid productId,
        Guid productUnitId,
        string sku,
        string productNameAr,
        string productNameEn,
        string unitNameAr,
        string unitNameEn,
        string unitCode,
        decimal quantity,
        decimal baseQuantity,
        decimal conversionFactorSnapshot,
        decimal unitPrice,
        decimal grossLineAmount,
        decimal discountAmount,
        byte? weightSource = null,
        Guid? manualWeightEnteredByEmployeeId = null)
    {
        EnsureDraft();
        if (_discounts.Count != 0)
            throw new InvalidOperationException("All invoice lines must be added before invoice discount snapshots are recorded.");
        var line = SalesInvoiceLine.Create(
            _lines.Count + 1, productId, productUnitId, sku, productNameAr, productNameEn,
            unitNameAr, unitNameEn, unitCode, quantity, baseQuantity, conversionFactorSnapshot,
            unitPrice, grossLineAmount, discountAmount, weightSource, manualWeightEnteredByEmployeeId);
        _lines.Add(line);
        SubtotalAmount += line.GrossLineAmount;
        DiscountAmount += line.DiscountAmount;
        FinalAmount = SubtotalAmount - DiscountAmount;
    }

    /// <summary>
    /// يسجل مكون خصم مرتبطاً ببند واحد (عرض منتج أو كوبون محدد للبند).
    /// قيمة الخصم تدخل مسبقاً ضمن DiscountAmount المحفوظ في SalesInvoiceLine؛ هذا السجل يوثق مصدرها ولا يضيفها مرة ثانية إلى إجمالي الفاتورة.
    /// </summary>
    public void AddLineDiscount(
        Guid salesInvoiceLineId,
        DiscountSourceType discountSourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc)
    {
        EnsureDraft();
        if (_discounts.Any(x => x.SalesInvoiceLineId is null))
            throw new InvalidOperationException("Line discounts must be recorded before basket discounts are applied.");
        if (appliedAtUtc < CreatedAtUtc ||
            (_discounts.Count > 0 && appliedAtUtc < _discounts.Max(x => x.AppliedAtUtc)))
            throw new ArgumentException("Discount application cannot precede invoice creation or an earlier invoice discount.", nameof(appliedAtUtc));

        var line = _lines.SingleOrDefault(x => x.Id == salesInvoiceLineId)
            ?? throw new ArgumentException("The discounted line does not belong to this invoice.", nameof(salesInvoiceLineId));
        if (_discounts.Any(x =>
            x.DiscountSourceType == discountSourceType &&
            x.SourceDefinitionId == sourceDefinitionId &&
            (discountSourceType == DiscountSourceType.Coupon || x.SalesInvoiceLineId == salesInvoiceLineId)))
            throw new InvalidOperationException("The same discount definition cannot be applied twice to its transaction scope.");

        var alreadyRecorded = _discounts
            .Where(x => x.SalesInvoiceLineId == salesInvoiceLineId)
            .Sum(x => x.DiscountAmount);
        if (discountAmount <= 0 || alreadyRecorded + discountAmount > line.DiscountAmount)
            throw new ArgumentOutOfRangeException(nameof(discountAmount), "Recorded line discount components cannot exceed the line's snapshotted discount total.");

        var discount = SalesInvoiceDiscount.CreateLineDiscount(
            Id, line.Id, discountSourceType, sourceDefinitionId, sourceVersion,
            description, discountAmount, appliedAtUtc);
        _discounts.Add(discount);
    }

    /// <summary>
    /// يطبق خصم سلة على البنود المؤهلة ويوزع قيمته بوحدات 0.001 وفق Largest Remainder.
    /// يجب إنهاء الخصومات قبل إضافة تخصيصات الدفع؛ تحفظ الحصص كلقطات غير قابلة لإعادة الحساب.
    /// </summary>
    public void AddBasketDiscount(
        DiscountSourceType sourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc,
        IReadOnlyCollection<Guid> eligibleSalesInvoiceLineIds)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(eligibleSalesInvoiceLineIds);
        if (_paymentAllocations.Count != 0)
            throw new InvalidOperationException("Basket discounts must be applied before payment allocations.");
        if (appliedAtUtc < CreatedAtUtc ||
            (_discounts.Count > 0 && appliedAtUtc < _discounts.Max(x => x.AppliedAtUtc)))
            throw new ArgumentException("Discount application cannot precede invoice creation or an earlier invoice discount.", nameof(appliedAtUtc));
        if (eligibleSalesInvoiceLineIds.Count == 0 ||
            eligibleSalesInvoiceLineIds.Any(x => x == Guid.Empty) ||
            eligibleSalesInvoiceLineIds.Distinct().Count() != eligibleSalesInvoiceLineIds.Count)
            throw new ArgumentException("Eligible invoice line identities must be non-empty and unique.", nameof(eligibleSalesInvoiceLineIds));
        if (sourceDefinitionId.HasValue && _discounts.Any(x =>
            x.DiscountSourceType == sourceType &&
            x.SourceDefinitionId == sourceDefinitionId &&
            (sourceType == DiscountSourceType.Coupon || x.SalesInvoiceLineId is null)))
            throw new InvalidOperationException("The same discount definition cannot be applied twice to its transaction scope.");

        var eligibleLines = eligibleSalesInvoiceLineIds
            .Select(id => _lines.SingleOrDefault(x => x.Id == id)
                ?? throw new ArgumentException("An eligible line does not belong to this invoice.", nameof(eligibleSalesInvoiceLineIds)))
            .Select(line => new
            {
                Line = line,
                Basis = line.NetLineAmount - _discountLineAllocations
                    .Where(x => x.SalesInvoiceLineId == line.Id)
                    .Sum(x => x.AllocatedAmount)
            })
            .ToList();

        if (eligibleLines.Any(x => x.Basis <= 0 || x.Basis * 1000m != decimal.Truncate(x.Basis * 1000m)))
            throw new InvalidOperationException("Every eligible line must have a positive allocation basis fitting decimal(18,3).");

        var totalBasis = eligibleLines.Sum(x => x.Basis);
        if (discountAmount > totalBasis)
            throw new ArgumentOutOfRangeException(nameof(discountAmount), "Basket discount cannot exceed the eligible lines' remaining net amount.");

        var discount = SalesInvoiceDiscount.CreateBasket(
            Id, sourceType, sourceDefinitionId, sourceVersion, description, discountAmount, appliedAtUtc);

        var exactShares = eligibleLines.Select(x =>
        {
            var exactShare = discountAmount * x.Basis / totalBasis;
            var wholeUnits = decimal.Floor(exactShare * 1000m);
            return new
            {
                x.Line,
                x.Basis,
                WholeUnits = wholeUnits,
                Remainder = exactShare * 1000m - wholeUnits
            };
        }).ToList();

        var remainingUnits = checked((int)(discountAmount * 1000m - exactShares.Sum(x => x.WholeUnits)));
        var residualRecipients = exactShares
            .OrderByDescending(x => x.Remainder)
            .ThenBy(x => x.Line.LineNumber)
            .ThenBy(x => x.Line.Id)
            .Take(remainingUnits)
            .Select(x => x.Line.Id)
            .ToHashSet();

        var newAllocations = exactShares.Select(share =>
        {
            var allocatedUnits = share.WholeUnits + (residualRecipients.Contains(share.Line.Id) ? 1m : 0m);
            return SalesInvoiceDiscountLineAllocation.Create(
                Id, discount.Id, share.Line.Id, share.Basis, allocatedUnits / 1000m);
        }).ToList();

        if (newAllocations.Sum(x => x.AllocatedAmount) != discount.DiscountAmount)
            throw new InvalidOperationException("Basket discount allocations must reconcile exactly to the source discount.");

        _discounts.Add(discount);
        _discountLineAllocations.AddRange(newAllocations);
        DiscountAmount += discount.DiscountAmount;
        FinalAmount = SubtotalAmount - DiscountAmount;
    }

    /// <summary>
    /// يضيف تخصيص دفعة مؤكدة للفاتورة بعد التحقق من مرجعها وسياق الوردية والجهاز والعملة والتوقيت.
    /// </summary>
    public void AddConfirmedPaymentAllocation(
        PaymentTransaction paymentTransaction,
        decimal allocatedAmount,
        DateTime allocatedAtUtc,
        Guid operationId)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(paymentTransaction);

        if (paymentTransaction.SourceType != PaymentSourceType.PosInvoice ||
            paymentTransaction.SourceTransactionId != Id)
            throw new ArgumentException("Payment transaction must reference this POS invoice.", nameof(paymentTransaction));
        if (paymentTransaction.CashierShiftId != CashierShiftId ||
            paymentTransaction.POSDeviceId != PosDeviceId)
            throw new ArgumentException("Payment transaction must use the invoice cashier shift and POS device.", nameof(paymentTransaction));
        if (!string.Equals(paymentTransaction.CurrencyCode, CurrencyCode, StringComparison.Ordinal))
            throw new ArgumentException("Payment transaction currency must match the invoice currency.", nameof(paymentTransaction));
        if (paymentTransaction.TransactionStatus != PaymentTransactionStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed payment transactions can be allocated.");
        if (paymentTransaction.ConfirmedAtUtc is null)
            throw new InvalidOperationException("A confirmed payment transaction must have a confirmation timestamp.");
        EnsureUtc(allocatedAtUtc, nameof(allocatedAtUtc));
        if (allocatedAtUtc < paymentTransaction.ConfirmedAtUtc.Value)
            throw new ArgumentException("Allocation cannot precede payment confirmation.", nameof(allocatedAtUtc));

        if (_paymentAllocations.Any(x => x.PaymentTransactionId == paymentTransaction.Id))
            throw new InvalidOperationException("A payment transaction cannot be allocated to this invoice more than once.");
        if (_paymentAllocations.Any(x => x.OperationId == operationId))
            throw new InvalidOperationException("An allocation operation cannot be repeated within the invoice.");
        if (allocatedAmount > paymentTransaction.Amount)
            throw new ArgumentOutOfRangeException(nameof(allocatedAmount), "Allocation cannot exceed the payment transaction amount.");
        var roundedPayableAmount = Math.Round(FinalAmount, 2, MidpointRounding.AwayFromZero);
        if (_paymentAllocations.Sum(x => x.AllocatedAmount) + allocatedAmount > roundedPayableAmount)
            throw new ArgumentOutOfRangeException(nameof(allocatedAmount), "Total payment allocations cannot exceed the rounded invoice amount.");

        var allocation = SalePaymentAllocation.Create(
            paymentTransaction.Id, paymentTransaction.PaymentMethodId, allocatedAmount, allocatedAtUtc, operationId);
        _paymentAllocations.Add(allocation);
    }

    /// <summary>
    /// يكمل الفاتورة بعد توفر البنود وتغطية المبلغ النهائي بالكامل بتخصيصات دفع مؤكدة؛ يستقبل رقم التسلسل المحجوز ضمن المعاملة المحلية.
    /// </summary>
    public void Complete(string invoiceNumber, int sequenceYear, long sequenceNumber, DateTime completedAtUtc)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("An invoice must contain at least one line.");

        foreach (var line in _lines)
        {
            var recordedLineDiscount = _discounts
                .Where(x => x.SalesInvoiceLineId == line.Id)
                .Sum(x => x.DiscountAmount);
            if (recordedLineDiscount != line.DiscountAmount)
                throw new InvalidOperationException("Every line-level discount must reconcile exactly to its discount-source snapshots.");
        }

        foreach (var basketDiscount in _discounts.Where(x => x.SalesInvoiceLineId is null))
        {
            var allocatedAmount = _discountLineAllocations
                .Where(x => x.SalesInvoiceDiscountId == basketDiscount.Id)
                .Sum(x => x.AllocatedAmount);
            if (allocatedAmount != basketDiscount.DiscountAmount)
                throw new InvalidOperationException("Every basket discount must reconcile exactly to its saved line allocations.");
        }

        if (_discounts.Sum(x => x.DiscountAmount) != DiscountAmount)
            throw new InvalidOperationException("Invoice discount components must reconcile exactly to the invoice discount total.");

        var roundedPayableAmount = Math.Round(FinalAmount, 2, MidpointRounding.AwayFromZero);
        if (_paymentAllocations.Count == 0 || _paymentAllocations.Sum(x => x.AllocatedAmount) != roundedPayableAmount)
            throw new InvalidOperationException("Confirmed payment allocations must cover the exact rounded final invoice amount.");
        if (string.IsNullOrWhiteSpace(invoiceNumber) || invoiceNumber.Length > 40)
            throw new ArgumentException("Invoice number is required and cannot exceed 40 characters.", nameof(invoiceNumber));
        if (sequenceYear <= 0 || sequenceNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber), "Invoice sequence values must be positive.");
        EnsureUtc(completedAtUtc, nameof(completedAtUtc));
        if (completedAtUtc < CreatedAtUtc) throw new ArgumentException("Completion cannot precede invoice creation.", nameof(completedAtUtc));

        FinalAmount = roundedPayableAmount;
        InvoiceNumber = invoiceNumber.Trim();
        SequenceYear = sequenceYear;
        SequenceNumber = sequenceNumber;
        CompletedAtUtc = completedAtUtc;
        Status = SalesInvoiceStatus.Completed;
    }

    /// <summary>
    /// يكمل البيع مع لقطات صفات الكتالوج التي حُلّت عند الإكمال؛ يجب إدخال مفتاح لكل بند ولو كانت قائمة صفاته فارغة.
    /// </summary>
    public void CompleteWithAttributeSnapshots(string invoiceNumber, int sequenceYear, long sequenceNumber,
        DateTime completedAtUtc,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<SalesInvoiceLineAttributeSnapshotInput>> snapshotsByInvoiceLine)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(snapshotsByInvoiceLine);
        if (snapshotsByInvoiceLine.Count != _lines.Count || _lines.Any(line => !snapshotsByInvoiceLine.ContainsKey(line.Id)))
            throw new ArgumentException("Completion snapshots must include every exact invoice line identity.", nameof(snapshotsByInvoiceLine));

        var prepared = new Dictionary<SalesInvoiceLine, List<SalesInvoiceLineAttributeSnapshot>>();
        foreach (var line in _lines)
        {
            var inputs = snapshotsByInvoiceLine[line.Id] ?? throw new ArgumentException("Attribute snapshot list cannot be null.", nameof(snapshotsByInvoiceLine));
            var snapshots = inputs.Select(SalesInvoiceLineAttributeSnapshot.Create).ToList();
            if (snapshots.Select(x => x.AttributeCode).Distinct(StringComparer.Ordinal).Count() != snapshots.Count)
                throw new InvalidOperationException("An invoice line can snapshot a product attribute only once.");
            prepared.Add(line, snapshots);
        }

        Complete(invoiceNumber, sequenceYear, sequenceNumber, completedAtUtc);
        foreach (var item in prepared) item.Key.AttachCompletionAttributeSnapshots(item.Value);
    }

    public void RecordBatchIssue(Guid invoiceLineId, Guid batchId, decimal quantity, decimal unitCost)
    {
        if (Status != SalesInvoiceStatus.Completed) throw new InvalidOperationException("Batch issues can be recorded only for a completed invoice.");
        var line = _lines.SingleOrDefault(x => x.Id == invoiceLineId) ?? throw new ArgumentException("Invoice line does not belong to this invoice.", nameof(invoiceLineId));
        if (_batchIssues.Any(x => x.SalesInvoiceLineId == invoiceLineId && x.InventoryBatchId == batchId)) throw new InvalidOperationException("A batch can be allocated once per invoice line.");
        if (_batchIssues.Where(x => x.SalesInvoiceLineId == invoiceLineId).Sum(x => x.QuantityIssued) + quantity > line.BaseQuantity) throw new ArgumentOutOfRangeException(nameof(quantity), "Batch issue quantity cannot exceed line base quantity.");
        _batchIssues.Add(SalesInvoiceBatchIssue.Create(invoiceLineId, line.ProductId, line.ProductUnitId, batchId, quantity, unitCost));
    }

    public void RecordCompositeComponentIssue(Guid invoiceLineId, Guid componentProductId, Guid componentUnitId, Guid batchId, decimal quantity, decimal unitCost)
    {
        if (Status != SalesInvoiceStatus.Completed) throw new InvalidOperationException("Component issues can be recorded only for a completed invoice.");
        if (!_lines.Any(x => x.Id == invoiceLineId)) throw new ArgumentException("Invoice line does not belong to this invoice.", nameof(invoiceLineId));
        if (_componentIssues.Any(x => x.SalesInvoiceLineId == invoiceLineId && x.InventoryBatchId == batchId && x.ComponentProductId == componentProductId)) throw new InvalidOperationException("A component batch is allocated once per invoice line.");
        _componentIssues.Add(CompositeSaleComponentIssue.Create(invoiceLineId, componentProductId, componentUnitId, batchId, quantity, unitCost));
    }

    public InvoicePrintRecord RecordPrint(Guid employeeId, DateTime atUtc, InvoicePrintType type, Guid? deviceId = null)
    {
        if (Status != SalesInvoiceStatus.Completed) throw new InvalidOperationException("Only completed invoices can be printed.");
        if (type == InvoicePrintType.Original && _printRecords.Any(x => x.Type == InvoicePrintType.Original)) throw new InvalidOperationException("Original invoice can be printed only once.");
        var record = InvoicePrintRecord.Create(Id, employeeId, atUtc, type, _printRecords.Count + 1, deviceId); _printRecords.Add(record); return record;
    }

    /// <summary>
    /// يسجل إلغاء فاتورة مسودة فقط؛ الفاتورة المكتملة تتطلب مسار الإلغاء المعتمد والتعويضات المالية والمخزنية خارج هذا السلوك.
    /// </summary>
    public void CancelDraft(Guid cancelledByEmployeeId, DateTime cancelledAtUtc, string reason)
    {
        EnsureDraft();
        EnsureIdentity(cancelledByEmployeeId, nameof(cancelledByEmployeeId));
        EnsureUtc(cancelledAtUtc, nameof(cancelledAtUtc));
        if (cancelledAtUtc < CreatedAtUtc) throw new ArgumentException("Cancellation cannot precede invoice creation.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            throw new ArgumentException("Cancellation reason is required and cannot exceed 1000 characters.", nameof(reason));

        CancelledByEmployeeId = cancelledByEmployeeId;
        CancelledAtUtc = cancelledAtUtc;
        CancellationReason = reason.Trim();
        Status = SalesInvoiceStatus.Cancelled;
    }

    private void EnsureDraft()
    {
        if (Status != SalesInvoiceStatus.Draft)
            throw new InvalidOperationException("Only draft invoices can be modified.");
    }

    private static void EnsureIdentity(Guid value, string name)
    {
        if (value == Guid.Empty) throw new ArgumentException("Identifier cannot be empty.", name);
    }

    private static void EnsureUtc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}
