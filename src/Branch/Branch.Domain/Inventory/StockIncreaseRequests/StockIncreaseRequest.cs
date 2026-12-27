using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StockIncreaseRequests;

/// <summary>
/// حالات طلب زيادة مخزون مصدره الفرع.
/// </summary>
public enum StockIncreaseRequestStatus : byte { Submitted = 1, UnderReview = 2, Approved = 3, Rejected = 4, Cancelled = 5, Closed = 6 }

/// <summary>
/// جذر طلب زيادة المخزون الاختياري الذي يرسله الفرع إلى Central.
/// </summary>
public sealed class StockIncreaseRequest : AggregateRoot
{
    private StockIncreaseRequest() { }
    public Guid SourceBranchId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public StockIncreaseRequestStatus Status { get; private set; }
    public static StockIncreaseRequest Submit(Guid branchId, Guid productId, Guid unitId, decimal quantity, string reason, Guid employeeId, DateTime atUtc, Guid operationId)
    {
        if (branchId == Guid.Empty || productId == Guid.Empty || unitId == Guid.Empty || employeeId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Branch, product, unit, employee and operation identities are required.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new() { SourceBranchId = branchId, ProductId = productId, ProductUnitId = unitId, RequestedQuantity = quantity, Reason = reason.Trim(), RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, OperationId = operationId, Status = StockIncreaseRequestStatus.Submitted };
    }
    public void Cancel() { if (Status is not (StockIncreaseRequestStatus.Submitted or StockIncreaseRequestStatus.UnderReview)) throw new InvalidOperationException("Only a pending request can be cancelled."); Status = StockIncreaseRequestStatus.Cancelled; }
    public void ApplyCentralDecision(bool approved) { if (Status is not (StockIncreaseRequestStatus.Submitted or StockIncreaseRequestStatus.UnderReview)) throw new InvalidOperationException("Request is not awaiting Central review."); Status = approved ? StockIncreaseRequestStatus.Approved : StockIncreaseRequestStatus.Rejected; }
}
