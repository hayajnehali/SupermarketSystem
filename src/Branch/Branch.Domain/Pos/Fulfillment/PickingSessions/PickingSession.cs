using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Pos.Fulfillment.PickingSessions;

public enum PickingSessionStatus : byte { Started = 1, InProgress = 2, Blocked = 3, Completed = 4 }
public enum FulfillmentLineStatus : byte { Pending = 1, Matched = 2, Mismatch = 3, Unavailable = 4, Completed = 5 }
public enum BarcodeScanResult : byte { Match = 1, Mismatch = 2, UnknownBarcode = 3 }

/// <summary>
/// محاولة مسح باركود append-only؛ تحفظ القيمة الأصلية ونتيجة الحل والموظف والوقت دون استبدال المحاولات السابقة.
/// </summary>
public sealed class PickingLineScan : EntityBase
{
    private PickingLineScan() { }
    public string ScannedBarcode { get; private set; } = string.Empty;
    public Guid? ResolvedProductId { get; private set; }
    public BarcodeScanResult ScanResult { get; private set; }
    public Guid ScannedByEmployeeId { get; private set; }
    public DateTime ScannedAtUtc { get; private set; }
    internal static PickingLineScan Create(string barcode, Guid? resolvedProductId, Guid employeeId, DateTime scannedAtUtc, Guid orderedProductId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(barcode);
        if (barcode.Length > 64) throw new ArgumentOutOfRangeException(nameof(barcode));
        if (resolvedProductId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Optional resolved product and required employee identities must be valid.");
        if (scannedAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(scannedAtUtc));
        var result = !resolvedProductId.HasValue ? BarcodeScanResult.UnknownBarcode :
            resolvedProductId.Value == orderedProductId ? BarcodeScanResult.Match : BarcodeScanResult.Mismatch;
        return new PickingLineScan { ScannedBarcode = barcode, ResolvedProductId = resolvedProductId, ScanResult = result,
            ScannedByEmployeeId = employeeId, ScannedAtUtc = scannedAtUtc };
    }
}

/// <summary>
/// بند تجهيز تابع لجلسة الالتقاط؛ لا يقبل منتجاً بديلاً ويمنع تجاوز الكمية المطلوبة.
/// </summary>
public sealed class PickingLine : EntityBase
{
    private readonly List<PickingLineScan> _scans = [];
    private PickingLine() { }
    public Guid OrderLineId { get; private set; }
    public Guid OrderedProductId { get; private set; }
    public decimal OrderedQuantity { get; private set; }
    public Guid? PickedProductId { get; private set; }
    public decimal PickedQuantity { get; private set; }
    public FulfillmentLineStatus Status { get; private set; } = FulfillmentLineStatus.Pending;
    public IReadOnlyCollection<PickingLineScan> Scans => _scans.AsReadOnly();

    internal static PickingLine Create(Guid orderLineId, Guid productId, decimal quantity)
    {
        if (orderLineId == Guid.Empty || productId == Guid.Empty) throw new ArgumentException("Order-line and product identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return new PickingLine { OrderLineId = orderLineId, OrderedProductId = productId, OrderedQuantity = quantity };
    }
    internal void RecordScan(string barcode, Guid? resolvedProductId, decimal pickedQuantity, Guid employeeId, DateTime atUtc)
    {
        if (Status is FulfillmentLineStatus.Unavailable or FulfillmentLineStatus.Completed)
            throw new InvalidOperationException("Unavailable or completed picking lines cannot be scanned again.");
        if (pickedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(pickedQuantity));
        var scan = PickingLineScan.Create(barcode, resolvedProductId, employeeId, atUtc, OrderedProductId);
        _scans.Add(scan);
        if (scan.ScanResult != BarcodeScanResult.Match) { Status = FulfillmentLineStatus.Mismatch; return; }
        if (PickedQuantity + pickedQuantity > OrderedQuantity)
        {
            _scans.Remove(scan);
            throw new InvalidOperationException("Picked quantity cannot exceed ordered quantity.");
        }
        PickedProductId = OrderedProductId;
        PickedQuantity += pickedQuantity;
        Status = PickedQuantity == OrderedQuantity ? FulfillmentLineStatus.Completed : FulfillmentLineStatus.Matched;
    }
    internal void MarkUnavailable()
    {
        if (Status is FulfillmentLineStatus.Completed or FulfillmentLineStatus.Unavailable)
            throw new InvalidOperationException("Picking line is already terminal.");
        Status = FulfillmentLineStatus.Unavailable;
    }
}

/// <summary>
/// جذر جلسة تجهيز الطلب في Branch؛ يحتفظ بكل محاولات المسح ويمنع الاستبدال التلقائي للمنتج المطلوب.
/// </summary>
public sealed class PickingSession : AggregateRoot
{
    private readonly List<PickingLine> _lines = [];
    private PickingSession() { }
    public Guid FulfillmentTaskId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid PickedByEmployeeId { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public PickingSessionStatus Status { get; private set; } = PickingSessionStatus.Started;
    public IReadOnlyCollection<PickingLine> Lines => _lines.AsReadOnly();

    public static PickingSession Create(Guid taskId, Guid orderId, Guid employeeId, DateTime startedAtUtc)
    {
        if (taskId == Guid.Empty || orderId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Task, order and employee identities are required.");
        EnsureUtc(startedAtUtc, nameof(startedAtUtc));
        return new PickingSession { FulfillmentTaskId = taskId, OrderId = orderId, PickedByEmployeeId = employeeId, StartedAtUtc = startedAtUtc };
    }
    public void AddLine(Guid orderLineId, Guid orderedProductId, decimal orderedQuantity)
    {
        if (Status != PickingSessionStatus.Started) throw new InvalidOperationException("Picking lines must be initialized before work starts.");
        if (_lines.Any(x => x.OrderLineId == orderLineId)) throw new InvalidOperationException("An order line can appear only once in a picking session.");
        _lines.Add(PickingLine.Create(orderLineId, orderedProductId, orderedQuantity));
    }
    public void StartWork()
    {
        if (Status != PickingSessionStatus.Started || _lines.Count == 0) throw new InvalidOperationException("A picking session requires lines before work starts.");
        Status = PickingSessionStatus.InProgress;
    }
    public BarcodeScanResult RecordScan(Guid pickingLineId, string barcode, Guid? resolvedProductId, decimal pickedQuantity, Guid scannedByEmployeeId, DateTime scannedAtUtc)
    {
        EnsureInProgress();
        var line = FindLine(pickingLineId);
        line.RecordScan(barcode, resolvedProductId, pickedQuantity, scannedByEmployeeId, scannedAtUtc);
        return line.Scans.Last().ScanResult;
    }
    public void MarkLineUnavailable(Guid pickingLineId)
    {
        EnsureInProgress(); FindLine(pickingLineId).MarkUnavailable();
    }
    public void Block()
    {
        EnsureInProgress(); Status = PickingSessionStatus.Blocked;
    }
    public void Resume()
    {
        if (Status != PickingSessionStatus.Blocked) throw new InvalidOperationException("Only a blocked picking session can resume.");
        Status = PickingSessionStatus.InProgress;
    }
    public void Complete(DateTime completedAtUtc)
    {
        EnsureInProgress();
        if (_lines.Any(x => x.Status is not (FulfillmentLineStatus.Completed or FulfillmentLineStatus.Unavailable)))
            throw new InvalidOperationException("Every picking line must be completed or explicitly marked unavailable.");
        EnsureUtc(completedAtUtc, nameof(completedAtUtc)); if (completedAtUtc < StartedAtUtc) throw new ArgumentOutOfRangeException(nameof(completedAtUtc));
        CompletedAtUtc = completedAtUtc; Status = PickingSessionStatus.Completed;
    }
    private PickingLine FindLine(Guid id) => id == Guid.Empty ? throw new ArgumentException("Picking-line identity cannot be empty.", nameof(id)) :
        _lines.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Picking line does not belong to this session.");
    private void EnsureInProgress() { if (Status != PickingSessionStatus.InProgress) throw new InvalidOperationException("Picking session is not in progress."); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
