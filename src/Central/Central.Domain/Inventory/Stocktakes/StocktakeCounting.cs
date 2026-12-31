using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Inventory.Stocktakes;

/// <summary>
/// حالات إسناد موظف العد ضمن جلسة الجرد.
/// </summary>
public enum StocktakeAssignmentStatus : byte { Active = 1, Completed = 2, Revoked = 3 }
/// <summary>
/// أسباب فرق الكمية التي تعتمدها معالجة الجرد.
/// </summary>
public enum StocktakeVarianceReasonCode : byte { Damage = 1, Expiry = 2, TheftOrLoss = 3, ReceivingError = 4, SaleError = 5, TransferError = 6, Other = 7 }
/// <summary>
/// حالات مراجعة فرق الجرد.
/// </summary>
public enum StocktakeVarianceCaseStatus : byte { Open = 1, UnderInvestigation = 2, AwaitingDecision = 3, Resolved = 4 }
/// <summary>
/// أنواع القرار المركزي لمعالجة فرق الجرد.
/// </summary>
public enum StocktakeVarianceDecisionType : byte { ApproveAdjustment = 1, RejectAdjustment = 2 }
/// <summary>
/// حالة الدفعة كما حفظت وقت تجميد الجرد.
/// </summary>
public enum StocktakeBatchStatusSnapshot : byte { Active = 1, Quarantined = 2, Expired = 3, Depleted = 4, Closed = 5 }

/// <summary>
/// لقطة ثابتة لرصيد دفعة وموقع عند تجميد نطاق الجرد.
/// </summary>
public sealed class StocktakeScopeLineBatchSnapshot : EntityBase
{
    private byte[] _sourceBalanceVersion = [];
    private StocktakeScopeLineBatchSnapshot() { }
    public Guid ScopeLineId { get; private set; }
    public Guid CentralInventoryBatchId { get; private set; }
    public Guid CentralWarehouseLocationId { get; private set; }
    public decimal OnHandQuantitySnapshot { get; private set; }
    public decimal ReservedQuantitySnapshot { get; private set; }
    public decimal QuarantinedQuantitySnapshot { get; private set; }
    public decimal OtherUnavailableQuantitySnapshot { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public StocktakeBatchStatusSnapshot BatchStatusSnapshot { get; private set; }
    public DateOnly? ExpiryDateSnapshot { get; private set; }
    public byte[] SourceBalanceVersion => _sourceBalanceVersion.ToArray();
    public DateTime CapturedAtUtc { get; private set; }

    internal static StocktakeScopeLineBatchSnapshot Create(Guid scopeLineId, Guid batchId, Guid locationId, decimal onHand,
        decimal reserved, decimal quarantined, decimal otherUnavailable, decimal unitCost,
        StocktakeBatchStatusSnapshot status, DateOnly? expiryDate, ReadOnlySpan<byte> sourceBalanceVersion, DateTime capturedAtUtc)
    {
        if (scopeLineId == Guid.Empty || batchId == Guid.Empty || locationId == Guid.Empty) throw new ArgumentException("Scope, batch and location identities are required.");
        if (onHand < 0 || reserved < 0 || quarantined < 0 || otherUnavailable < 0)
            throw new ArgumentOutOfRangeException(nameof(onHand), "Inventory snapshot quantities cannot be negative.");
        if (reserved + quarantined + otherUnavailable > onHand)
            throw new ArgumentException("Unavailable quantity buckets cannot exceed on-hand quantity.");
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (sourceBalanceVersion.Length != 8) throw new ArgumentException("Source balance version must contain exactly eight bytes.", nameof(sourceBalanceVersion));
        StocktakeAssignment.EnsureUtc(capturedAtUtc, nameof(capturedAtUtc));
        return new StocktakeScopeLineBatchSnapshot { ScopeLineId = scopeLineId, CentralInventoryBatchId = batchId,
            CentralWarehouseLocationId = locationId, OnHandQuantitySnapshot = onHand,
            ReservedQuantitySnapshot = reserved, QuarantinedQuantitySnapshot = quarantined,
            OtherUnavailableQuantitySnapshot = otherUnavailable, UnitCostSnapshot = unitCost,
            BatchStatusSnapshot = status, ExpiryDateSnapshot = expiryDate,
            _sourceBalanceVersion = sourceBalanceVersion.ToArray(), CapturedAtUtc = capturedAtUtc };
    }
}

/// <summary>
/// إسناد موظف مركزي لعد مخزون عام أو لسطر نطاق جرد محدد.
/// </summary>
public sealed class StocktakeAssignment : EntityBase
{
    private StocktakeAssignment() { }
    public Guid AssignedEmployeeId { get; private set; }
    public Guid? StocktakeScopeLineId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public StocktakeAssignmentStatus Status { get; private set; } = StocktakeAssignmentStatus.Active;

    internal static StocktakeAssignment Create(Guid employeeId, Guid? scopeLineId, DateTime atUtc, Guid assignedByUserId)
    {
        if (employeeId == Guid.Empty || scopeLineId == Guid.Empty || assignedByUserId == Guid.Empty) throw new ArgumentException("Assignment identities must be valid.");
        EnsureUtc(atUtc, nameof(atUtc));
        return new StocktakeAssignment { AssignedEmployeeId = employeeId, StocktakeScopeLineId = scopeLineId, AssignedAtUtc = atUtc, AssignedByUserId = assignedByUserId };
    }
    internal void Complete(DateTime atUtc) { EnsureActive(); EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); CompletedAtUtc = atUtc; Status = StocktakeAssignmentStatus.Completed; }
    internal void Revoke(DateTime atUtc) { EnsureActive(); EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); CompletedAtUtc = atUtc; Status = StocktakeAssignmentStatus.Revoked; }
    private void EnsureActive() { if (Status != StocktakeAssignmentStatus.Active) throw new InvalidOperationException("Only an active assignment can change state."); }
    internal static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// سطر عد لجلسة جرد مع دعم العد الأول وإعادة العد.
/// </summary>
public sealed class StocktakeLine : EntityBase
{
    private StocktakeLine() { }
    public Guid ScopeLineId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public decimal EnteredQuantity { get; private set; }
    public Guid EnteredProductUnitId { get; private set; }
    public decimal BaseUnitConversionFactorSnapshot { get; private set; }
    public DateTime? ConversionEffectiveFromUtc { get; private set; }
    public decimal CountedQuantity { get; private set; }
    public Guid CountedByEmployeeId { get; private set; }
    public DateTime CountedAtUtc { get; private set; }
    public byte CountSequence => 1;
    public Guid? DeviceId { get; private set; }
    public Guid OperationId { get; private set; }

    internal static StocktakeLine Create(Guid scopeLineId, Guid baseUnitId, Guid assignmentId, decimal enteredQuantity,
        Guid enteredUnitId, decimal conversionFactor, DateTime? conversionEffectiveFromUtc, decimal countedQuantity,
        Guid employeeId, DateTime countedAtUtc, Guid? deviceId, Guid operationId)
    {
        EnsureIdentity(scopeLineId, nameof(scopeLineId)); EnsureIdentity(baseUnitId, nameof(baseUnitId)); EnsureIdentity(assignmentId, nameof(assignmentId));
        EnsureIdentity(enteredUnitId, nameof(enteredUnitId)); EnsureIdentity(employeeId, nameof(employeeId)); EnsureIdentity(operationId, nameof(operationId));
        if (deviceId == Guid.Empty) throw new ArgumentException("Device identity cannot be empty when supplied.", nameof(deviceId));
        ValidateCount(enteredQuantity, baseUnitId, enteredUnitId, conversionFactor, conversionEffectiveFromUtc, countedQuantity, countedAtUtc);
        return new StocktakeLine { ScopeLineId = scopeLineId, AssignmentId = assignmentId, EnteredQuantity = enteredQuantity,
            EnteredProductUnitId = enteredUnitId, BaseUnitConversionFactorSnapshot = conversionFactor,
            ConversionEffectiveFromUtc = conversionEffectiveFromUtc, CountedQuantity = countedQuantity,
            CountedByEmployeeId = employeeId, CountedAtUtc = countedAtUtc, DeviceId = deviceId, OperationId = operationId };
    }
    internal static void ValidateCount(decimal entered, Guid baseUnitId, Guid enteredUnitId, decimal factor,
        DateTime? effectiveFrom, decimal normalized, DateTime atUtc)
    {
        if (entered < 0 || normalized < 0) throw new ArgumentOutOfRangeException(nameof(entered));
        if (factor <= 0) throw new ArgumentOutOfRangeException(nameof(factor));
        StocktakeAssignment.EnsureUtc(atUtc, nameof(atUtc));
        if (enteredUnitId == baseUnitId)
        {
            if (factor != 1m || effectiveFrom.HasValue) throw new ArgumentException("Base-unit counts require factor 1 and no conversion timestamp.");
        }
        else
        {
            if (!effectiveFrom.HasValue) throw new ArgumentException("Converted-unit counts require the conversion effective timestamp.", nameof(effectiveFrom));
            StocktakeAssignment.EnsureUtc(effectiveFrom.Value, nameof(effectiveFrom));
            if (effectiveFrom.Value > atUtc) throw new ArgumentOutOfRangeException(nameof(effectiveFrom));
        }
        if (decimal.Round(entered * factor, 3, MidpointRounding.AwayFromZero) != normalized)
            throw new ArgumentException("Normalized count does not match the immutable conversion snapshot.", nameof(normalized));
    }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
}

/// <summary>
/// إعادة عد موثقة لسطر جرد قبل اعتماد القرار.
/// </summary>
public sealed class StocktakeRecount : EntityBase
{
    private StocktakeRecount() { }
    public Guid StocktakeLineId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public decimal EnteredQuantity { get; private set; }
    public Guid EnteredProductUnitId { get; private set; }
    public decimal BaseUnitConversionFactorSnapshot { get; private set; }
    public DateTime? ConversionEffectiveFromUtc { get; private set; }
    public decimal RecountedQuantity { get; private set; }
    public Guid RecountedByEmployeeId { get; private set; }
    public DateTime RecountedAtUtc { get; private set; }
    public byte RecountSequence { get; private set; }
    public string? Reason { get; private set; }
    public Guid OperationId { get; private set; }
    internal static StocktakeRecount Create(Guid lineId, Guid baseUnitId, Guid assignmentId, decimal entered,
        Guid enteredUnitId, decimal factor, DateTime? conversionEffectiveFromUtc, decimal normalized, Guid employeeId,
        DateTime atUtc, byte sequence, string? reason, Guid operationId)
    {
        if (lineId == Guid.Empty || assignmentId == Guid.Empty || employeeId == Guid.Empty || operationId == Guid.Empty || enteredUnitId == Guid.Empty)
            throw new ArgumentException("Recount identities must be valid.");
        if (sequence < 2) throw new ArgumentOutOfRangeException(nameof(sequence));
        if (sequence > 2 && string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Further recounts require a reason.", nameof(reason));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        StocktakeLine.ValidateCount(entered, baseUnitId, enteredUnitId, factor, conversionEffectiveFromUtc, normalized, atUtc);
        return new StocktakeRecount { StocktakeLineId = lineId, AssignmentId = assignmentId, EnteredQuantity = entered,
            EnteredProductUnitId = enteredUnitId, BaseUnitConversionFactorSnapshot = factor, ConversionEffectiveFromUtc = conversionEffectiveFromUtc,
            RecountedQuantity = normalized, RecountedByEmployeeId = employeeId, RecountedAtUtc = atUtc,
            RecountSequence = sequence, Reason = reason, OperationId = operationId };
    }
}

/// <summary>
/// حالة فرق مخزون تخضع للمراجعة والتحقيق والقرار المركزي.
/// </summary>
public sealed class StocktakeVarianceCase : EntityBase
{
    private readonly List<StocktakeVarianceDecision> _decisions = [];
    private StocktakeVarianceCase() { }
    public Guid ScopeLineId { get; private set; }
    public decimal FinalCountQuantity { get; private set; }
    public decimal SystemQuantitySnapshot { get; private set; }
    public decimal VarianceQuantity { get; private set; }
    public StocktakeVarianceReasonCode? ReasonCode { get; private set; }
    public string? OtherReasonDescription { get; private set; }
    public string? InvestigationNotes { get; private set; }
    public StocktakeVarianceCaseStatus Status { get; private set; } = StocktakeVarianceCaseStatus.Open;
    public int? CurrentDecisionSequence { get; private set; }
    public IReadOnlyCollection<StocktakeVarianceDecision> GetDecisions() => _decisions.AsReadOnly();

    internal static StocktakeVarianceCase Create(Guid scopeLineId, decimal finalCount, decimal systemQuantity,
        StocktakeVarianceReasonCode? reasonCode, string? otherDescription, string? notes, DateTime createdAtUtc)
    {
        if (scopeLineId == Guid.Empty) throw new ArgumentException("Scope line identity is required.", nameof(scopeLineId));
        if (finalCount < 0 || systemQuantity < 0) throw new ArgumentOutOfRangeException(nameof(finalCount));
        var variance = finalCount - systemQuantity;
        if (variance == 0) throw new ArgumentException("A variance case requires a non-zero difference.", nameof(finalCount));
        if (reasonCode.HasValue && !Enum.IsDefined(reasonCode.Value)) throw new ArgumentOutOfRangeException(nameof(reasonCode));
        if (reasonCode == StocktakeVarianceReasonCode.Other && string.IsNullOrWhiteSpace(otherDescription))
            throw new ArgumentException("Other variance reason requires a description.", nameof(otherDescription));
        if (reasonCode != StocktakeVarianceReasonCode.Other && otherDescription is not null)
            throw new ArgumentException("Other reason description is allowed only for the Other code.", nameof(otherDescription));
        if (otherDescription?.Length > 1000 || notes?.Length > 2000) throw new ArgumentOutOfRangeException(nameof(otherDescription));
        StocktakeAssignment.EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new StocktakeVarianceCase { ScopeLineId = scopeLineId, FinalCountQuantity = finalCount,
            SystemQuantitySnapshot = systemQuantity, VarianceQuantity = variance, ReasonCode = reasonCode,
            OtherReasonDescription = otherDescription, InvestigationNotes = notes, CreatedAtUtc = createdAtUtc };
    }

    internal void StartInvestigation()
    {
        if (Status is not (StocktakeVarianceCaseStatus.Open or StocktakeVarianceCaseStatus.UnderInvestigation))
            throw new InvalidOperationException("A resolved variance case cannot re-enter investigation.");
        Status = StocktakeVarianceCaseStatus.UnderInvestigation;
    }

    internal StocktakeVarianceDecision Decide(StocktakeVarianceDecisionType decision, decimal? approvedQuantity,
        string reason, Guid actorId, DateTime atUtc, Guid operationId)
    {
        if (Status is StocktakeVarianceCaseStatus.Resolved)
            throw new InvalidOperationException("A resolved variance case cannot receive another decision.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        var record = StocktakeVarianceDecision.Create(_decisions.Count + 1, decision, approvedQuantity,
            Math.Abs(VarianceQuantity), reason, actorId, atUtc, operationId);
        if (_decisions.Any(x => x.OperationId == operationId)) throw new InvalidOperationException("Decision operation identity already exists.");
        _decisions.Add(record);
        CurrentDecisionSequence = record.DecisionSequence;
        Status = StocktakeVarianceCaseStatus.Resolved;
        return record;
    }

    internal StocktakeVarianceDecisionAllocation AddDecisionAllocation(Guid decisionId, Guid batchId, Guid branchId,
        decimal quantity, decimal unitCost, bool createsBatch)
    {
        var decision = _decisions.SingleOrDefault(x => x.Id == decisionId)
            ?? throw new ArgumentException("Decision does not belong to this variance case.", nameof(decisionId));
        decision.AddAllocation(batchId, branchId, quantity, unitCost, createsBatch);
        return decision.Allocations.Last();
    }
}

/// <summary>
/// قرار مركزي موثق لمعالجة فرق مخزون محدد.
/// </summary>
public sealed class StocktakeVarianceDecision : EntityBase
{
    private readonly List<StocktakeVarianceDecisionAllocation> _allocations = [];
    private StocktakeVarianceDecision() { }
    public int DecisionSequence { get; private set; }
    public StocktakeVarianceDecisionType Decision { get; private set; }
    public decimal? ApprovedAdjustmentQuantity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public IReadOnlyCollection<StocktakeVarianceDecisionAllocation> Allocations => _allocations.AsReadOnly();

    internal void AddAllocation(Guid batchId, Guid branchId, decimal quantity, decimal unitCost, bool createsBatch)
    {
        if (Decision != StocktakeVarianceDecisionType.ApproveAdjustment || !ApprovedAdjustmentQuantity.HasValue)
            throw new InvalidOperationException("Only an approved adjustment can have stock allocations.");
        if (_allocations.Any(x => x.CentralInventoryBatchId == batchId && x.BranchId == branchId))
            throw new InvalidOperationException("A batch/location allocation can occur once per decision.");
        if (_allocations.Sum(x => x.AllocatedQuantity) + quantity > ApprovedAdjustmentQuantity.Value)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Allocated quantity cannot exceed the approved adjustment.");
        _allocations.Add(StocktakeVarianceDecisionAllocation.Create(batchId, branchId, quantity, unitCost, createsBatch));
    }

    internal static StocktakeVarianceDecision Create(int sequence, StocktakeVarianceDecisionType decision,
        decimal? approvedQuantity, decimal absoluteVariance, string reason, Guid actorId, DateTime atUtc, Guid operationId)
    {
        if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        if (decision == StocktakeVarianceDecisionType.ApproveAdjustment)
        {
            if (!approvedQuantity.HasValue || approvedQuantity <= 0 || approvedQuantity > absoluteVariance)
                throw new ArgumentOutOfRangeException(nameof(approvedQuantity), "Approved quantity must be positive and cannot exceed the absolute variance.");
        }
        else if (approvedQuantity.HasValue) throw new ArgumentException("Rejected decisions cannot include an approved quantity.", nameof(approvedQuantity));
        if (actorId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Decision identities are required.");
        StocktakeAssignment.EnsureUtc(atUtc, nameof(atUtc));
        return new StocktakeVarianceDecision { DecisionSequence = sequence, Decision = decision,
            ApprovedAdjustmentQuantity = approvedQuantity, Reason = reason, DecidedByUserId = actorId,
            DecidedAtUtc = atUtc, OperationId = operationId };
    }
}
