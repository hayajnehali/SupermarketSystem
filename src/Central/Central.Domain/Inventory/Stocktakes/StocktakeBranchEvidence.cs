using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Inventory.Stocktakes;

/// <summary>
/// حالات إقرار الفرع بتجميد مخزون جلسة الجرد.
/// </summary>
public enum StocktakeFreezeAcknowledgementStatus : byte { Pending = 1, Frozen = 2, Failed = 3, Released = 4 }
/// <summary>
/// أنواع أحداث دورة جلسة الجرد المركزي.
/// </summary>
public enum StocktakeSessionEventType : byte { Created = 1, FreezeRequested = 2, FreezeConfirmed = 3, CountingStarted = 4, RecountStarted = 5, InvestigationStarted = 6, Closed = 7, Cancelled = 8 }

/// <summary>
/// إقرار فرع ثابت بنتيجة التجميد أو فك القفل لجلسة الجرد.
/// </summary>
public sealed class StocktakeFreezeAcknowledgement : EntityBase
{
    private StocktakeFreezeAcknowledgement() { }
    public Guid BranchId { get; private set; }
    public Guid BranchOperationId { get; private set; }
    public StocktakeFreezeAcknowledgementStatus Status { get; private set; }
    public DateTime? AcknowledgedAtUtc { get; private set; }
    public string? SnapshotHash { get; private set; }
    public string? RejectionCode { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    internal static StocktakeFreezeAcknowledgement Create(Guid branchId, Guid operationId) { if (branchId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Branch and operation identities are required."); return new() { BranchId = branchId, BranchOperationId = operationId, Status = StocktakeFreezeAcknowledgementStatus.Pending }; }
    internal void RecordFrozen(DateTime atUtc, string snapshotHash) { EnsurePending(); EnsureUtc(atUtc); EnsureRequiredText(snapshotHash, 128); Status = StocktakeFreezeAcknowledgementStatus.Frozen; AcknowledgedAtUtc = atUtc; SnapshotHash = snapshotHash; }
    internal void RecordFailure(DateTime atUtc, string rejectionCode) { EnsurePending(); EnsureUtc(atUtc); EnsureRequiredText(rejectionCode, 100); Status = StocktakeFreezeAcknowledgementStatus.Failed; AcknowledgedAtUtc = atUtc; RejectionCode = rejectionCode; }
    internal void RecordReleased(DateTime atUtc) { if (Status != StocktakeFreezeAcknowledgementStatus.Frozen) throw new InvalidOperationException("Only a frozen branch can be released."); EnsureUtc(atUtc); if (atUtc < AcknowledgedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = StocktakeFreezeAcknowledgementStatus.Released; ReleasedAtUtc = atUtc; }
    private void EnsurePending() { if (Status != StocktakeFreezeAcknowledgementStatus.Pending) throw new InvalidOperationException("Freeze acknowledgement is already final."); }
    private static void EnsureUtc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
    private static void EnsureRequiredText(string s, int max) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(nameof(s)); }
}

/// <summary>
/// حدث غير قابل للاستبدال يشرح انتقال جلسة الجرد المركزي.
/// </summary>
public sealed class StocktakeSessionEvent : EntityBase
{
    private StocktakeSessionEvent() { }
    public StocktakeSessionEventType Type { get; private set; }
    public Guid ActorUserId { get; private set; }
    public Guid OperationId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string? Reason { get; private set; }
    internal static StocktakeSessionEvent Create(StocktakeSessionEventType type, Guid actor, Guid operationId, DateTime atUtc, string? reason)
    { if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (actor == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Actor and operation identities are required."); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); if (reason?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { Type = type, ActorUserId = actor, OperationId = operationId, OccurredAtUtc = atUtc, Reason = reason }; }
}

/// <summary>
/// تخصيص كمية تسوية الجرد إلى دفعة وموقع وفق لقطة التكلفة المعتمدة.
/// </summary>
public sealed class StocktakeVarianceDecisionAllocation : EntityBase
{
    private StocktakeVarianceDecisionAllocation() { }
    public Guid CentralInventoryBatchId { get; private set; }
    public Guid BranchId { get; private set; }
    public decimal AllocatedQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public bool CreatesAdjustmentBatch { get; private set; }
    internal static StocktakeVarianceDecisionAllocation Create(Guid batchId, Guid branchId, decimal quantity, decimal cost, bool createsBatch)
    { if (batchId == Guid.Empty || branchId == Guid.Empty) throw new ArgumentException("Batch and branch identities are required."); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost)); return new() { CentralInventoryBatchId = batchId, BranchId = branchId, AllocatedQuantity = quantity, UnitCostSnapshot = cost, CreatesAdjustmentBatch = createsBatch }; }
}
