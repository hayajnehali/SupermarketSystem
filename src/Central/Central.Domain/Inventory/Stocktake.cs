using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Inventory;

public enum StocktakeType : byte { Full = 1, Partial = 2, Surprise = 3 }
public enum StocktakeStatus : byte { Draft = 1, Freezing = 2, Counting = 3, Recount = 4, Investigation = 5, AwaitingClosure = 6, Closed = 7, Cancelled = 8 }

/// <summary>
/// سطر نطاق الجرد؛ يحتفظ بالكمية المتوقعة كلقطة بعد تأكيد تجميد الفرع.
/// </summary>
public sealed class StocktakeScopeLine : EntityBase
{
    private readonly List<StocktakeScopeLineBatchSnapshot> _batchSnapshots = [];
    private StocktakeScopeLine() { }
    public Guid ProductId { get; private set; }
    public Guid? WarehouseLocationId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal? ExpectedQuantitySnapshot { get; private set; }
    public int ScopeSequence { get; private set; }
    public IReadOnlyCollection<StocktakeScopeLineBatchSnapshot> GetBatchSnapshots() => _batchSnapshots.AsReadOnly();
    internal static StocktakeScopeLine Create(Guid productId, Guid? locationId, Guid unitId, int sequence)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty || locationId == Guid.Empty) throw new ArgumentException("Product, unit and optional location identities must be valid.");
        if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        return new StocktakeScopeLine { ProductId = productId, WarehouseLocationId = locationId, ProductUnitId = unitId, ScopeSequence = sequence };
    }
    internal void CaptureExpectedQuantity(decimal quantity)
    {
        if (ExpectedQuantitySnapshot.HasValue) throw new InvalidOperationException("Expected quantity snapshot is immutable once captured.");
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        ExpectedQuantitySnapshot = quantity;
    }
    internal void CaptureBatchSnapshot(StocktakeScopeLineBatchSnapshot snapshot)
    {
        if (ExpectedQuantitySnapshot.HasValue) throw new InvalidOperationException("Batch snapshots are immutable after the freeze is confirmed.");
        if (_batchSnapshots.Any(x => x.CentralInventoryBatchId == snapshot.CentralInventoryBatchId &&
            x.CentralWarehouseLocationId == snapshot.CentralWarehouseLocationId))
            throw new InvalidOperationException("A batch/location can be captured once per stocktake scope line.");
        _batchSnapshots.Add(snapshot);
    }
}

/// <summary>
/// جذر جرد مركزي؛ يدير التجميد والعد والتحقيق والإغلاق، بينما تنفيذ قفل الحركة الفعلي في Branch.
/// </summary>
public sealed class Stocktake : AggregateRoot
{
    private readonly List<StocktakeScopeLine> _scopeLines = [];
    private readonly List<StocktakeAssignment> _assignments = [];
    private readonly List<StocktakeLine> _counts = [];
    private readonly List<StocktakeRecount> _recounts = [];
    private readonly List<StocktakeVarianceCase> _varianceCases = [];
    private readonly List<StocktakeScopeLineBatchSnapshot> _batchSnapshots = [];
    private readonly List<StocktakeFreezeAcknowledgement> _freezeAcknowledgements = [];
    private readonly List<StocktakeSessionEvent> _sessionEvents = [];
    private Stocktake() { }
    public Guid BranchId { get; private set; }
    public string StocktakeCode { get; private set; } = string.Empty;
    public StocktakeType Type { get; private set; }
    public StocktakeStatus Status { get; private set; } = StocktakeStatus.Draft;
    public DateTime CreatedAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? FreezeRequestedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public IReadOnlyCollection<StocktakeScopeLine> ScopeLines => _scopeLines.AsReadOnly();
    public IReadOnlyCollection<StocktakeAssignment> GetAssignments() => _assignments.AsReadOnly();
    public IReadOnlyCollection<StocktakeLine> GetLines() => _counts.AsReadOnly();
    public IReadOnlyCollection<StocktakeRecount> GetRecounts() => _recounts.AsReadOnly();
    public IReadOnlyCollection<StocktakeVarianceCase> GetVarianceCases() => _varianceCases.AsReadOnly();
    public IReadOnlyCollection<StocktakeScopeLineBatchSnapshot> GetBatchSnapshots() => _batchSnapshots.AsReadOnly();
    public IReadOnlyCollection<StocktakeFreezeAcknowledgement> GetFreezeAcknowledgements() => _freezeAcknowledgements.AsReadOnly();
    public IReadOnlyCollection<StocktakeSessionEvent> GetSessionEvents() => _sessionEvents.AsReadOnly();

    public static Stocktake Create(Guid branchId, string code, StocktakeType type, Guid actorId, DateTime createdAtUtc)
    {
        Identity(branchId, nameof(branchId)); Identity(actorId, nameof(actorId)); Required(code, 50, nameof(code));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new Stocktake { BranchId = branchId, StocktakeCode = code, Type = type, CreatedByUserId = actorId, CreatedAtUtc = createdAtUtc };
    }
    public void AddScopeLine(Guid productId, Guid? locationId, Guid unitId)
    {
        EnsureDraft();
        var line = StocktakeScopeLine.Create(productId, locationId, unitId, _scopeLines.Count + 1);
        if (_scopeLines.Any(x => x.ProductId == productId && x.WarehouseLocationId == locationId))
            throw new InvalidOperationException("A product/location cannot be duplicated in a stocktake scope.");
        _scopeLines.Add(line);
    }
    public void RequestFreeze(DateTime atUtc)
    {
        EnsureDraft(); if (_scopeLines.Count == 0) throw new InvalidOperationException("A stocktake requires at least one scope line.");
        Utc(atUtc, nameof(atUtc)); if (atUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        FreezeRequestedAtUtc = atUtc; Status = StocktakeStatus.Freezing;
    }
    public StocktakeFreezeAcknowledgement AddFreezeAcknowledgement(Guid branchId, Guid operationId)
    {
        if (Status != StocktakeStatus.Freezing) throw new InvalidOperationException("Freeze acknowledgements are accepted only while a freeze is pending.");
        if (_freezeAcknowledgements.Any(x => x.BranchId == branchId || x.BranchOperationId == operationId)) throw new InvalidOperationException("Branch freeze acknowledgement must be unique.");
        var acknowledgement = StocktakeFreezeAcknowledgement.Create(branchId, operationId); _freezeAcknowledgements.Add(acknowledgement); return acknowledgement;
    }
    public void RecordBranchFrozen(Guid acknowledgementId, DateTime atUtc, string snapshotHash)
    {
        var acknowledgement = _freezeAcknowledgements.SingleOrDefault(x => x.Id == acknowledgementId) ?? throw new ArgumentException("Freeze acknowledgement does not belong to this stocktake.", nameof(acknowledgementId));
        acknowledgement.RecordFrozen(atUtc, snapshotHash);
    }
    public void RecordBranchFreezeFailure(Guid acknowledgementId, DateTime atUtc, string rejectionCode)
    {
        var acknowledgement = _freezeAcknowledgements.SingleOrDefault(x => x.Id == acknowledgementId) ?? throw new ArgumentException("Freeze acknowledgement does not belong to this stocktake.", nameof(acknowledgementId));
        acknowledgement.RecordFailure(atUtc, rejectionCode);
    }
    public void RecordBranchLockReleased(Guid acknowledgementId, DateTime atUtc)
    {
        var acknowledgement = _freezeAcknowledgements.SingleOrDefault(x => x.Id == acknowledgementId) ?? throw new ArgumentException("Freeze acknowledgement does not belong to this stocktake.", nameof(acknowledgementId));
        acknowledgement.RecordReleased(atUtc);
    }
    public StocktakeSessionEvent RecordSessionEvent(StocktakeSessionEventType type, Guid actor, Guid operationId, DateTime atUtc, string? reason = null)
    {
        if (_sessionEvents.Any(x => x.OperationId == operationId)) throw new InvalidOperationException("Session operation has already been recorded.");
        if (_sessionEvents.Count > 0 && atUtc < _sessionEvents[^1].OccurredAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        var record = StocktakeSessionEvent.Create(type, actor, operationId, atUtc, reason); _sessionEvents.Add(record); return record;
    }
    public StocktakeScopeLineBatchSnapshot AddBatchSnapshot(Guid scopeLineId, Guid batchId, Guid locationId,
        decimal onHand, decimal reserved, decimal quarantined, decimal otherUnavailable, decimal unitCost,
        StocktakeBatchStatusSnapshot status, DateOnly? expiryDate, ReadOnlySpan<byte> sourceBalanceVersion, DateTime capturedAtUtc)
    {
        if (Status != StocktakeStatus.Freezing) throw new InvalidOperationException("Batch snapshots can only be added while freeze is pending.");
        var scope = _scopeLines.SingleOrDefault(x => x.Id == scopeLineId) ?? throw new InvalidOperationException("Scope line does not belong to this stocktake.");
        if (capturedAtUtc < FreezeRequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(capturedAtUtc));
        var snapshot = StocktakeScopeLineBatchSnapshot.Create(scopeLineId, batchId, locationId, onHand, reserved, quarantined,
            otherUnavailable, unitCost, status, expiryDate, sourceBalanceVersion, capturedAtUtc);
        if (_batchSnapshots.Any(x => x.ScopeLineId == scopeLineId && x.CentralInventoryBatchId == batchId && x.CentralWarehouseLocationId == locationId))
            throw new InvalidOperationException("A batch/location can be captured only once per stocktake scope line.");
        _batchSnapshots.Add(snapshot);
        scope.CaptureBatchSnapshot(snapshot);
        return snapshot;
    }
    public void ConfirmBranchFreeze(IReadOnlyDictionary<Guid, decimal> expectedQuantities, DateTime startedAtUtc)
    {
        if (Status != StocktakeStatus.Freezing) throw new InvalidOperationException("Stocktake is not waiting for Branch freeze acknowledgement.");
        ArgumentNullException.ThrowIfNull(expectedQuantities); Utc(startedAtUtc, nameof(startedAtUtc));
        if (startedAtUtc < FreezeRequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(startedAtUtc));
        if (expectedQuantities.Count != _scopeLines.Count || _scopeLines.Any(line => !expectedQuantities.ContainsKey(line.Id)))
            throw new ArgumentException("Freeze evidence must contain exactly one quantity for every scope line.", nameof(expectedQuantities));
        if (expectedQuantities.Values.Any(quantity => quantity < 0))
            throw new ArgumentOutOfRangeException(nameof(expectedQuantities), "Expected quantities cannot be negative.");
        foreach (var line in _scopeLines)
        {
            var batchOnHand = _batchSnapshots.Where(x => x.ScopeLineId == line.Id).Sum(x => x.OnHandQuantitySnapshot);
            if (batchOnHand != expectedQuantities[line.Id])
                throw new ArgumentException("Batch snapshot on-hand quantities must exactly equal the Branch expected quantity for every scope line.", nameof(expectedQuantities));
        }
        foreach (var line in _scopeLines) line.CaptureExpectedQuantity(expectedQuantities[line.Id]);
        StartedAtUtc = startedAtUtc; Status = StocktakeStatus.Counting;
    }
    public void BeginRecount() { if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Investigation)) throw new InvalidOperationException("Only a counting or investigated stocktake can enter recount."); Status = StocktakeStatus.Recount; }
    public StocktakeAssignment AssignEmployee(Guid employeeId, Guid? scopeLineId, DateTime assignedAtUtc, Guid assignedByUserId)
    {
        if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Recount or StocktakeStatus.Investigation))
            throw new InvalidOperationException("Assignments can be managed only after the Branch freeze is confirmed.");
        if (scopeLineId.HasValue && !_scopeLines.Any(x => x.Id == scopeLineId.Value))
            throw new InvalidOperationException("Assignment scope line does not belong to this stocktake.");
        var assignment = StocktakeAssignment.Create(employeeId, scopeLineId, assignedAtUtc, assignedByUserId);
        if (_assignments.Any(x => x.Status == StocktakeAssignmentStatus.Active && x.AssignedEmployeeId == employeeId &&
            x.StocktakeScopeLineId == scopeLineId))
            throw new InvalidOperationException("An employee can have only one active assignment for the same stocktake scope.");
        _assignments.Add(assignment);
        return assignment;
    }
    public void CompleteAssignment(Guid assignmentId, DateTime completedAtUtc) => FindActiveAssignment(assignmentId).Complete(completedAtUtc);
    public void RevokeAssignment(Guid assignmentId, DateTime revokedAtUtc) => FindActiveAssignment(assignmentId).Revoke(revokedAtUtc);
    public StocktakeLine RecordCount(Guid scopeLineId, Guid assignmentId, decimal enteredQuantity, Guid enteredProductUnitId,
        decimal conversionFactorSnapshot, DateTime? conversionEffectiveFromUtc, decimal countedQuantity,
        Guid countedByEmployeeId, DateTime countedAtUtc, Guid? deviceId, Guid operationId)
    {
        if (Status != StocktakeStatus.Counting) throw new InvalidOperationException("The first count requires a counting stocktake.");
        var scope = _scopeLines.SingleOrDefault(x => x.Id == scopeLineId) ?? throw new InvalidOperationException("Scope line does not belong to this stocktake.");
        if (scope.ExpectedQuantitySnapshot is null) throw new InvalidOperationException("Expected quantity must be captured before counting.");
        var assignment = FindActiveAssignment(assignmentId);
        ValidateAssignment(assignment, scopeLineId, countedByEmployeeId);
        if (_counts.Any(x => x.ScopeLineId == scopeLineId)) throw new InvalidOperationException("A scope line can have only one first count.");
        EnsureOperationIdUnused(operationId);
        var line = StocktakeLine.Create(scopeLineId, scope.ProductUnitId, assignmentId, enteredQuantity, enteredProductUnitId,
            conversionFactorSnapshot, conversionEffectiveFromUtc, countedQuantity, countedByEmployeeId, countedAtUtc, deviceId, operationId);
        _counts.Add(line);
        if (countedQuantity != scope.ExpectedQuantitySnapshot) Status = StocktakeStatus.Recount;
        return line;
    }
    public StocktakeRecount RecordRecount(Guid stocktakeLineId, Guid assignmentId, decimal enteredQuantity,
        Guid enteredProductUnitId, decimal conversionFactorSnapshot, DateTime? conversionEffectiveFromUtc,
        decimal recountedQuantity, Guid recountedByEmployeeId, DateTime recountedAtUtc, string? reason, Guid operationId)
    {
        if (Status != StocktakeStatus.Recount) throw new InvalidOperationException("The stocktake is not awaiting a recount.");
        var line = _counts.SingleOrDefault(x => x.Id == stocktakeLineId) ?? throw new InvalidOperationException("Count line does not belong to this stocktake.");
        var scope = _scopeLines.Single(x => x.Id == line.ScopeLineId);
        var assignment = FindActiveAssignment(assignmentId);
        ValidateAssignment(assignment, line.ScopeLineId, recountedByEmployeeId);
        var sequence = checked((byte)(_recounts.Count(x => x.StocktakeLineId == stocktakeLineId) + 2));
        EnsureOperationIdUnused(operationId);
        var recount = StocktakeRecount.Create(stocktakeLineId, scope.ProductUnitId, assignmentId, enteredQuantity,
            enteredProductUnitId, conversionFactorSnapshot, conversionEffectiveFromUtc, recountedQuantity,
            recountedByEmployeeId, recountedAtUtc, sequence, reason, operationId);
        _recounts.Add(recount);
        Status = recountedQuantity == line.CountedQuantity ? StocktakeStatus.Counting : StocktakeStatus.Investigation;
        return recount;
    }
    public StocktakeVarianceCase OpenVarianceCase(Guid scopeLineId, StocktakeVarianceReasonCode? reasonCode,
        string? otherReasonDescription, string? investigationNotes, DateTime createdAtUtc)
    {
        if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Investigation)) throw new InvalidOperationException("Variance cases require a counted stocktake under Central review.");
        var scope = _scopeLines.SingleOrDefault(x => x.Id == scopeLineId) ?? throw new InvalidOperationException("Scope line does not belong to this stocktake.");
        var count = _counts.SingleOrDefault(x => x.ScopeLineId == scopeLineId) ?? throw new InvalidOperationException("A first count is required before variance review.");
        var latestRecount = _recounts.Where(x => x.StocktakeLineId == count.Id).OrderByDescending(x => x.RecountSequence).FirstOrDefault();
        var finalCount = latestRecount?.RecountedQuantity ?? count.CountedQuantity;
        var varianceCase = StocktakeVarianceCase.Create(scopeLineId, finalCount, scope.ExpectedQuantitySnapshot!.Value,
            reasonCode, otherReasonDescription, investigationNotes, createdAtUtc);
        if (_varianceCases.Any(x => x.ScopeLineId == scopeLineId)) throw new InvalidOperationException("A scope line can have only one variance case.");
        _varianceCases.Add(varianceCase);
        return varianceCase;
    }
    public StocktakeVarianceDecision DecideVariance(Guid varianceCaseId, StocktakeVarianceDecisionType decision,
        decimal? approvedQuantity, string reason, Guid actorId, DateTime decidedAtUtc, Guid operationId)
    {
        var varianceCase = _varianceCases.SingleOrDefault(x => x.Id == varianceCaseId)
            ?? throw new InvalidOperationException("Variance case does not belong to this stocktake.");
        var decisionRecord = varianceCase.Decide(decision, approvedQuantity, reason, actorId, decidedAtUtc, operationId);
        if (_varianceCases.All(x => x.Status == StocktakeVarianceCaseStatus.Resolved)) Status = StocktakeStatus.Counting;
        return decisionRecord;
    }
    public StocktakeVarianceDecisionAllocation AllocateVarianceDecision(Guid varianceCaseId, Guid decisionId,
        Guid batchId, Guid branchId, decimal quantity, decimal unitCost, bool createsBatch)
    {
        if (Status is StocktakeStatus.Closed or StocktakeStatus.Cancelled) throw new InvalidOperationException("A closed stocktake cannot allocate variance adjustments.");
        var varianceCase = _varianceCases.SingleOrDefault(x => x.Id == varianceCaseId)
            ?? throw new InvalidOperationException("Variance case does not belong to this stocktake.");
        return varianceCase.AddDecisionAllocation(decisionId, batchId, branchId, quantity, unitCost, createsBatch);
    }
    public void BeginInvestigation() { if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Recount)) throw new InvalidOperationException("Stocktake cannot enter investigation from its current state."); Status = StocktakeStatus.Investigation; }
    public void AwaitClosure()
    {
        if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Recount or StocktakeStatus.Investigation))
            throw new InvalidOperationException("Stocktake is not ready for closure.");
        if (_counts.Count != _scopeLines.Count) throw new InvalidOperationException("Every scope line requires a first count before closure.");
        if (_counts.Any(x => x.CountedQuantity != _scopeLines.Single(s => s.Id == x.ScopeLineId).ExpectedQuantitySnapshot &&
            !_recounts.Any(r => r.StocktakeLineId == x.Id)))
            throw new InvalidOperationException("Every count that differs from the expected quantity requires a recount.");
        if (_counts.Any(x => _recounts.Where(r => r.StocktakeLineId == x.Id).OrderByDescending(r => r.RecountSequence).FirstOrDefault() is { } latest &&
            latest.RecountedQuantity != x.CountedQuantity && !_varianceCases.Any(c => c.ScopeLineId == x.ScopeLineId && c.Status == StocktakeVarianceCaseStatus.Resolved)))
            throw new InvalidOperationException("Differing first and second counts require a resolved variance case before closure.");
        if (_varianceCases.Any(x => x.Status != StocktakeVarianceCaseStatus.Resolved))
            throw new InvalidOperationException("Every opened variance case must be resolved before closure.");
        if (Status is StocktakeStatus.Recount or StocktakeStatus.Investigation)
            throw new InvalidOperationException("Recount or investigation must finish before closure.");
        Status = StocktakeStatus.AwaitingClosure;
    }
    public void Close(DateTime closedAtUtc)
    {
        if (Status != StocktakeStatus.AwaitingClosure) throw new InvalidOperationException("Only a stocktake awaiting closure can be closed.");
        Utc(closedAtUtc, nameof(closedAtUtc)); if (closedAtUtc < StartedAtUtc) throw new ArgumentOutOfRangeException(nameof(closedAtUtc));
        ClosedAtUtc = closedAtUtc; Status = StocktakeStatus.Closed;
    }
    public void Cancel(DateTime cancelledAtUtc, string reason)
    {
        if (Status is StocktakeStatus.Closed or StocktakeStatus.Cancelled) throw new InvalidOperationException("A terminal stocktake cannot be cancelled.");
        Utc(cancelledAtUtc, nameof(cancelledAtUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        CancelledAtUtc = cancelledAtUtc; CancellationReason = reason; Status = StocktakeStatus.Cancelled;
    }
    private void EnsureDraft() { if (Status != StocktakeStatus.Draft) throw new InvalidOperationException("Stocktake scope is immutable after freeze is requested."); }
    private StocktakeAssignment FindActiveAssignment(Guid id) => id == Guid.Empty ? throw new ArgumentException("Assignment identity cannot be empty.", nameof(id)) :
        _assignments.SingleOrDefault(x => x.Id == id && x.Status == StocktakeAssignmentStatus.Active) ?? throw new InvalidOperationException("Active assignment does not belong to this stocktake.");
    private static void ValidateAssignment(StocktakeAssignment assignment, Guid scopeLineId, Guid employeeId)
    {
        if (assignment.AssignedEmployeeId != employeeId) throw new InvalidOperationException("The counter must match the assigned employee.");
        if (assignment.StocktakeScopeLineId.HasValue && assignment.StocktakeScopeLineId.Value != scopeLineId)
            throw new InvalidOperationException("The assignment is scoped to a different stocktake line.");
    }
    private void EnsureOperationIdUnused(Guid operationId)
    {
        if (operationId == Guid.Empty) throw new ArgumentException("Operation identity cannot be empty.", nameof(operationId));
        if (_counts.Any(x => x.OperationId == operationId) || _recounts.Any(x => x.OperationId == operationId))
            throw new InvalidOperationException("Operation identity has already been used in this stocktake.");
    }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
