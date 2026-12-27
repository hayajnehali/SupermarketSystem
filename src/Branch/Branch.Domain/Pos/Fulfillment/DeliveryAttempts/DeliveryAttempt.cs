using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.Pos.Fulfillment.DeliveryAttempts;

public enum DeliveryAttemptStatus : byte { Delivered = 1, Failed = 2 }

/// <summary>
/// جذر محاولة التوصيل الوحيدة للطلب في Branch؛ يثبت نتيجة التسليم أو سبب الفشل دون إنشاء محاولة بديلة تلقائياً.
/// </summary>
public sealed class DeliveryAttempt : AggregateRoot
{
    private DeliveryAttempt() { }
    public Guid OrderId { get; private set; }
    public Guid DeliveryAssignmentId { get; private set; }
    public byte AttemptNumber { get; private set; } = 1;
    public DeliveryAttemptStatus Status { get; private set; }
    public DateTime AttemptedAtUtc { get; private set; }
    public Guid RecordedByEmployeeId { get; private set; }
    public string? FailureReason { get; private set; }
    public Guid OperationId { get; private set; }

    public static DeliveryAttempt Record(Guid orderId, Guid deliveryAssignmentId, byte attemptNumber, DeliveryAttemptStatus status,
        DateTime attemptedAtUtc, Guid recordedByEmployeeId, string? failureReason, Guid operationId)
    {
        if (orderId == Guid.Empty || deliveryAssignmentId == Guid.Empty || recordedByEmployeeId == Guid.Empty || operationId == Guid.Empty)
            throw new ArgumentException("Order, assignment, employee and operation identities are required.");
        if (attemptNumber != 1) throw new ArgumentOutOfRangeException(nameof(attemptNumber), "First-release delivery permits exactly one attempt.");
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (attemptedAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(attemptedAtUtc));
        if (status == DeliveryAttemptStatus.Failed)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);
            if (failureReason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(failureReason));
        }
        else if (failureReason is not null) throw new ArgumentException("Failure reason is not allowed for a delivered attempt.", nameof(failureReason));
        return new DeliveryAttempt { OrderId = orderId, DeliveryAssignmentId = deliveryAssignmentId, AttemptNumber = attemptNumber,
            Status = status, AttemptedAtUtc = attemptedAtUtc, RecordedByEmployeeId = recordedByEmployeeId,
            FailureReason = failureReason, OperationId = operationId };
    }
}
