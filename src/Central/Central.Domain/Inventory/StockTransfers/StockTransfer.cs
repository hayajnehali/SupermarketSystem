using System.Text.Json;
using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Inventory.StockTransfers;

public enum StockTransferStatus : byte { Requested = 1, Approved = 2, Rejected = 3, Dispatched = 4, PartiallyReceived = 5, Received = 6, DifferenceReview = 7, Closed = 8 }
public enum StockTransferEventType : byte { Requested = 1, Approved = 2, Rejected = 3, DispatchAuthorized = 4, Dispatched = 5, ReceiptAuthorized = 6, Received = 7, DifferenceRecorded = 8, Closed = 9 }

/// <summary>
/// بند تحويل مخزون؛ يحفظ لقطة دفعة المصدر والتكلفة والكمية المطلوبة والموافق عليها والمرسلة.
/// </summary>
public sealed class StockTransferLine : EntityBase
{
    private StockTransferLine() { }
    public int LineNumber { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid CentralSourceInventoryBatchId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public decimal ApprovedQuantity { get; private set; }
    public decimal? DispatchedQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    internal static StockTransferLine Create(int number, Guid productId, Guid unitId, Guid sourceBatchId, decimal requested, decimal cost)
    {
        if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number));
        if (productId == Guid.Empty || unitId == Guid.Empty || sourceBatchId == Guid.Empty) throw new ArgumentException("Product, unit and source-batch identities are required.");
        if (requested <= 0) throw new ArgumentOutOfRangeException(nameof(requested));
        if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
        return new StockTransferLine { LineNumber = number, ProductId = productId, ProductUnitId = unitId,
            CentralSourceInventoryBatchId = sourceBatchId, RequestedQuantity = requested, UnitCostSnapshot = cost };
    }
    internal void Approve(decimal quantity)
    {
        if (quantity < 0 || quantity > RequestedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        ApprovedQuantity = quantity;
    }
    internal void Dispatch(decimal quantity)
    {
        if (quantity < 0 || quantity > ApprovedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity));
        DispatchedQuantity = quantity;
    }
}

/// <summary>
/// دفعة استلام مستقلة لجزء من بند التحويل؛ يسمح التصميم بأكثر من استلام لنفس البند.
/// </summary>
public sealed class StockTransferReceiptLine : EntityBase
{
    private StockTransferReceiptLine() { }
    public Guid StockTransferLineId { get; private set; }
    public Guid DestinationBranchId { get; private set; }
    public Guid SourceRecordId { get; private set; }
    public Guid ReceiptAuthorizationId { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public Guid DestinationInventoryBatchId { get; private set; }
    public Guid InventoryMovementId { get; private set; }
    public Guid InventoryMovementLineId { get; private set; }
    public Guid ReceivedByEmployeeId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    internal static StockTransferReceiptLine Create(Guid lineId, Guid destinationBranchId, Guid sourceRecordId, Guid authorizationId,
        decimal quantity, Guid batchId, Guid movementId, Guid movementLineId, Guid employeeId, DateTime atUtc, Guid operationId)
    {
        if (new[] { lineId, destinationBranchId, sourceRecordId, authorizationId, batchId, movementId, movementLineId, employeeId, operationId }.Any(x => x == Guid.Empty))
            throw new ArgumentException("All receipt correlation and physical-evidence identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new StockTransferReceiptLine { StockTransferLineId = lineId, DestinationBranchId = destinationBranchId, SourceRecordId = sourceRecordId,
            ReceiptAuthorizationId = authorizationId, ReceivedQuantity = quantity, DestinationInventoryBatchId = batchId,
            InventoryMovementId = movementId, InventoryMovementLineId = movementLineId, ReceivedByEmployeeId = employeeId,
            ReceivedAtUtc = atUtc, OperationId = operationId };
    }
}

/// <summary>
/// حدث تحويل مخزون append-only؛ يمنع إعادة استخدام OperationId داخل التحويل.
/// </summary>
public sealed class StockTransferEvent : EntityBase
{
    private StockTransferEvent() { }
    public StockTransferEventType EventType { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string? Reason { get; private set; }
    public Guid OperationId { get; private set; }
    public string? EventPayload { get; private set; }
    internal static StockTransferEvent Create(StockTransferEventType type, Guid actorId, DateTime atUtc, string? reason, Guid operationId, string? payload)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (actorId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Actor and operation identities are required.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (reason?.Length > 1000 || payload?.Length > 2000) throw new ArgumentOutOfRangeException(nameof(payload));
        if (payload is not null)
        {
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("Event payload must be a JSON object.", nameof(payload));
        }
        return new StockTransferEvent { EventType = type, ActorUserId = actorId, OccurredAtUtc = atUtc,
            Reason = reason, OperationId = operationId, EventPayload = payload };
    }
}

/// <summary>
/// جذر تحويل المخزون المركزي؛ يدير اعتماد المصدر والوجهة والإرسال والاستلام الجزئي وتسوية الفروقات.
/// </summary>
public sealed class StockTransfer : AggregateRoot
{
    private readonly List<StockTransferLine> _lines = [];
    private readonly List<StockTransferReceiptLine> _receiptLines = [];
    private readonly List<StockTransferEvent> _events = [];
    private readonly HashSet<Guid> _authorizedReceiptIds = [];
    private StockTransfer() { }
    public string TransferNumber { get; private set; } = string.Empty;
    public Guid SourceBranchId { get; private set; }
    public Guid DestinationBranchId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public StockTransferStatus Status { get; private set; } = StockTransferStatus.Requested;
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? RejectedByUserId { get; private set; }
    public DateTime? RejectedAtUtc { get; private set; }
    public Guid? DispatchedByUserId { get; private set; }
    public DateTime? DispatchedAtUtc { get; private set; }
    public Guid? ReceivedByUserId { get; private set; }
    public DateTime? ReceivedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public IReadOnlyCollection<StockTransferLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<StockTransferReceiptLine> ReceiptLines => _receiptLines.AsReadOnly();
    public IReadOnlyCollection<StockTransferEvent> Events => _events.AsReadOnly();

    public static StockTransfer Create(string transferNumber, Guid sourceBranchId, Guid destinationBranchId,
        Guid requestedByEmployeeId, Guid requestedByUserId, DateTime requestedAtUtc, string reason, Guid operationId)
    {
        EnsureRequiredText(transferNumber, 50, nameof(transferNumber)); EnsureIdentity(sourceBranchId, nameof(sourceBranchId));
        EnsureIdentity(destinationBranchId, nameof(destinationBranchId)); EnsureIdentity(requestedByEmployeeId, nameof(requestedByEmployeeId)); EnsureIdentity(requestedByUserId, nameof(requestedByUserId));
        if (sourceBranchId == destinationBranchId) throw new ArgumentException("Source and destination branches must differ.");
        EnsureRequiredText(reason, 1000, nameof(reason)); EnsureUtc(requestedAtUtc, nameof(requestedAtUtc));
        var transfer = new StockTransfer { TransferNumber = transferNumber, SourceBranchId = sourceBranchId,
            DestinationBranchId = destinationBranchId, RequestedByEmployeeId = requestedByEmployeeId,
            RequestedAtUtc = requestedAtUtc, Reason = reason };
        transfer.AddEvent(StockTransferEventType.Requested, requestedByUserId, requestedAtUtc, reason, operationId, null);
        return transfer;
    }
    public void AddLine(Guid productId, Guid productUnitId, Guid sourceBatchId, decimal requestedQuantity, decimal unitCostSnapshot)
    {
        EnsureRequested();
        if (_lines.Any(x => x.ProductId == productId && x.CentralSourceInventoryBatchId == sourceBatchId))
            throw new InvalidOperationException("The same source batch/product cannot be duplicated in one transfer.");
        _lines.Add(StockTransferLine.Create(_lines.Count + 1, productId, productUnitId, sourceBatchId, requestedQuantity, unitCostSnapshot));
    }
    public void Approve(Guid actorUserId, DateTime atUtc, IReadOnlyDictionary<Guid, decimal> approvedQuantities, Guid operationId)
    {
        EnsureRequested(); EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(atUtc, nameof(atUtc));
        ValidateCompleteQuantities(approvedQuantities, (line, quantity) => quantity <= line.RequestedQuantity);
        if (approvedQuantities.Values.Sum() <= 0) throw new InvalidOperationException("At least one positive line quantity must be approved.");
        foreach (var line in _lines) line.Approve(approvedQuantities[line.Id]);
        AddEvent(StockTransferEventType.Approved, actorUserId, atUtc, null, operationId, null);
        ApprovedByUserId = actorUserId; ApprovedAtUtc = atUtc; Status = StockTransferStatus.Approved;
    }
    public void Reject(Guid actorUserId, DateTime atUtc, string reason, Guid operationId)
    {
        EnsureRequested(); EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(atUtc, nameof(atUtc)); EnsureRequiredText(reason, 1000, nameof(reason));
        AddEvent(StockTransferEventType.Rejected, actorUserId, atUtc, reason, operationId, null);
        RejectedByUserId = actorUserId; RejectedAtUtc = atUtc; Status = StockTransferStatus.Rejected;
    }
    public void Dispatch(Guid actorUserId, DateTime atUtc, IReadOnlyDictionary<Guid, decimal> dispatchedQuantities,
        Guid authorizationOperationId, Guid operationId)
    {
        if (Status != StockTransferStatus.Approved) throw new InvalidOperationException("Only an approved transfer can be dispatched.");
        EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(atUtc, nameof(atUtc));
        ValidateCompleteQuantities(dispatchedQuantities, (line, quantity) => quantity <= line.ApprovedQuantity);
        if (dispatchedQuantities.Values.Sum() <= 0) throw new InvalidOperationException("At least one positive line quantity must be dispatched.");
        if (authorizationOperationId == operationId) throw new ArgumentException("Dispatch authorization and dispatch events require distinct operation identities.");
        var authorizationEvent = BuildEvent(StockTransferEventType.DispatchAuthorized, actorUserId, atUtc, null, authorizationOperationId, null);
        var dispatchedEvent = BuildEvent(StockTransferEventType.Dispatched, actorUserId, atUtc, null, operationId, null);
        _events.Add(authorizationEvent); _events.Add(dispatchedEvent);
        foreach (var line in _lines) line.Dispatch(dispatchedQuantities[line.Id]);
        DispatchedByUserId = actorUserId; DispatchedAtUtc = atUtc; Status = StockTransferStatus.Dispatched;
    }
    public void AuthorizeReceipt(Guid actorUserId, Guid receiptAuthorizationId, DateTime atUtc, Guid operationId)
    {
        if (Status is not (StockTransferStatus.Dispatched or StockTransferStatus.PartiallyReceived))
            throw new InvalidOperationException("Transfer is not awaiting destination receipt.");
        EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureIdentity(receiptAuthorizationId, nameof(receiptAuthorizationId)); EnsureUtc(atUtc, nameof(atUtc));
        if (_authorizedReceiptIds.Contains(receiptAuthorizationId) || _receiptLines.Any(x => x.ReceiptAuthorizationId == receiptAuthorizationId))
            throw new InvalidOperationException("Receipt authorization identity has already been used.");
        AddEvent(StockTransferEventType.ReceiptAuthorized, actorUserId, atUtc, null, operationId, null);
        _authorizedReceiptIds.Add(receiptAuthorizationId);
    }
    public void RecordReceiptInstallment(Guid transferLineId, Guid sourceRecordId, Guid receiptAuthorizationId, decimal receivedQuantity,
        Guid destinationInventoryBatchId, Guid inventoryMovementId, Guid inventoryMovementLineId, Guid receivedByEmployeeId,
        Guid actorUserId, DateTime receivedAtUtc, Guid operationId)
    {
        if (Status is not (StockTransferStatus.Dispatched or StockTransferStatus.PartiallyReceived))
            throw new InvalidOperationException("Transfer is not awaiting destination receipt.");
        EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(receivedAtUtc, nameof(receivedAtUtc));
        var line = _lines.SingleOrDefault(x => x.Id == transferLineId) ?? throw new InvalidOperationException("Transfer line does not belong to this transfer.");
        if (!_authorizedReceiptIds.Contains(receiptAuthorizationId) || _receiptLines.Any(x => x.ReceiptAuthorizationId == receiptAuthorizationId || x.OperationId == operationId))
            throw new InvalidOperationException("A unique Central receipt authorization is required before recording the Branch receipt.");
        if (DispatchedAtUtc.HasValue && receivedAtUtc < DispatchedAtUtc.Value)
            throw new ArgumentOutOfRangeException(nameof(receivedAtUtc), "Receipt cannot precede dispatch.");
        var alreadyReceived = _receiptLines.Where(x => x.StockTransferLineId == transferLineId).Sum(x => x.ReceivedQuantity);
        if (!line.DispatchedQuantity.HasValue || alreadyReceived + receivedQuantity > line.DispatchedQuantity.Value)
            throw new InvalidOperationException("Receipt quantity cannot exceed the remaining dispatched quantity.");
        var receipt = StockTransferReceiptLine.Create(transferLineId, DestinationBranchId, sourceRecordId, receiptAuthorizationId,
            receivedQuantity, destinationInventoryBatchId, inventoryMovementId, inventoryMovementLineId, receivedByEmployeeId, receivedAtUtc, operationId);
        AddEvent(StockTransferEventType.Received, actorUserId, receivedAtUtc, null, operationId, null);
        _receiptLines.Add(receipt); _authorizedReceiptIds.Remove(receiptAuthorizationId); ReceivedByUserId = actorUserId; ReceivedAtUtc = receivedAtUtc;
        var allReceived = _lines.All(x => _receiptLines.Where(r => r.StockTransferLineId == x.Id).Sum(r => r.ReceivedQuantity) == x.DispatchedQuantity);
        Status = allReceived ? StockTransferStatus.Received : StockTransferStatus.PartiallyReceived;
    }
    public void MarkDifferenceForReview(Guid actorUserId, DateTime atUtc, string reason, Guid operationId)
    {
        if (Status is not (StockTransferStatus.PartiallyReceived or StockTransferStatus.Received))
            throw new InvalidOperationException("Only a dispatched transfer with receipt evidence can enter difference review.");
        EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(atUtc, nameof(atUtc)); EnsureRequiredText(reason, 1000, nameof(reason));
        AddEvent(StockTransferEventType.DifferenceRecorded, actorUserId, atUtc, reason, operationId, null);
        Status = StockTransferStatus.DifferenceReview;
    }
    public void Close(Guid actorUserId, DateTime atUtc, Guid operationId)
    {
        if (Status is not (StockTransferStatus.Received or StockTransferStatus.DifferenceReview))
            throw new InvalidOperationException("Only a received or reconciled transfer can be closed.");
        EnsureIdentity(actorUserId, nameof(actorUserId)); EnsureUtc(atUtc, nameof(atUtc));
        AddEvent(StockTransferEventType.Closed, actorUserId, atUtc, null, operationId, null);
        Status = StockTransferStatus.Closed;
    }
    private void ValidateCompleteQuantities(IReadOnlyDictionary<Guid, decimal> quantities, Func<StockTransferLine, decimal, bool> isValid)
    {
        ArgumentNullException.ThrowIfNull(quantities);
        if (_lines.Count == 0 || quantities.Count != _lines.Count || _lines.Any(x => !quantities.ContainsKey(x.Id)))
            throw new ArgumentException("The decision must contain exactly one quantity for every transfer line.", nameof(quantities));
        foreach (var line in _lines)
            if (quantities[line.Id] < 0 || !isValid(line, quantities[line.Id]))
                throw new ArgumentOutOfRangeException(nameof(quantities), "Transfer quantity is outside the permitted line bounds.");
    }
    private StockTransferEvent BuildEvent(StockTransferEventType type, Guid actor, DateTime atUtc, string? reason, Guid operationId, string? payload)
    {
        if (_events.Any(x => x.OperationId == operationId)) throw new InvalidOperationException("Operation identity has already been used for this transfer.");
        if (_events.Count > 0 && atUtc < _events[^1].OccurredAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc), "Transfer event timestamps must be chronological.");
        return StockTransferEvent.Create(type, actor, atUtc, reason, operationId, payload);
    }
    private void AddEvent(StockTransferEventType type, Guid actor, DateTime atUtc, string? reason, Guid operationId, string? payload)
        => _events.Add(BuildEvent(type, actor, atUtc, reason, operationId, payload));
    private void EnsureRequested() { if (Status != StockTransferStatus.Requested) throw new InvalidOperationException("Transfer request is no longer editable."); }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
