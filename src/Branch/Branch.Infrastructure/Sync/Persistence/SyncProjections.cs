namespace Branch.Infrastructure.Sync.Persistence;

/// <summary>
/// يسجّل رسالة صادرة محلية غير قابلة للتعديل في صندوق الصادر مع حالة التسليم والمحاولات.
/// </summary>
public sealed class BranchOutboxMessageProjection
{
    private BranchOutboxMessageProjection()
    {
    }

    public Guid OutboxMessageId { get; private set; }
    public Guid MessageId { get; private set; }
    public Guid OperationId { get; private set; }
    public string MessageType { get; private set; } = string.Empty;
    public int SchemaVersion { get; private set; }
    public byte SourceSystem { get; private set; }
    public Guid? BranchId { get; private set; }
    public string? AggregateType { get; private set; }
    public string? AggregateId { get; private set; }
    public long? AggregateSequence { get; private set; }
    public Guid CorrelationId { get; private set; }
    public Guid? CausationId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public byte[] PayloadHash { get; private set; } = [];
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public byte DeliveryStatus { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime AvailableAtUtc { get; private set; }
    public string? LeaseOwner { get; private set; }
    public DateTime? LeaseUntilUtc { get; private set; }
    public DateTime? LastAttemptAtUtc { get; private set; }
    public DateTime? AcknowledgedAtUtc { get; private set; }
    public string? LastErrorCode { get; private set; }
    public DateTime? LastErrorAtUtc { get; private set; }
}

/// <summary>
/// يسجّل إيصال رسالة واردة محلياً مع حالة المعالجة والنتيجة المخزنة وآخر خطأ.
/// </summary>
public sealed class BranchInboxMessageProjection
{
    private BranchInboxMessageProjection()
    {
    }

    public Guid InboxMessageId { get; private set; }
    public byte SourceSystem { get; private set; }
    public Guid MessageId { get; private set; }
    public Guid OperationId { get; private set; }
    public string MessageType { get; private set; } = string.Empty;
    public int SchemaVersion { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public Guid? CausationId { get; private set; }
    public byte[] PayloadHash { get; private set; } = [];
    public string Payload { get; private set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; private set; }
    public byte ProcessingStatus { get; private set; }
    public string? LeaseOwner { get; private set; }
    public DateTime? LeaseUntilUtc { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime? NextAttemptAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public string? OutcomeCode { get; private set; }
    public string? OutcomePayload { get; private set; }
    public string? LastErrorCode { get; private set; }
    public DateTime? LastErrorAtUtc { get; private set; }
}

/// <summary>
/// يسجّل سجل العمليات المكتملة لمنع إعادة تنفيذ العملية مع نطاق المعالجة وبصمة الطلب.
/// </summary>
public sealed class BranchProcessedOperationProjection
{
    private BranchProcessedOperationProjection()
    {
    }

    public Guid ProcessedOperationId { get; private set; }
    public string ProcessingScope { get; private set; } = string.Empty;
    public Guid? BranchId { get; private set; }
    public Guid OperationId { get; private set; }
    public string OperationType { get; private set; } = string.Empty;
    public byte[] RequestHash { get; private set; } = [];
    public string ResultCode { get; private set; } = string.Empty;
    public string? ResultPayload { get; private set; }
    public Guid? FirstMessageId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public DateTime CompletedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل نقطة تقدم تدفق المزامنة لكل اتجاه وفرع واسم تدفق.
/// </summary>
public sealed class BranchSyncCheckpointProjection
{
    private BranchSyncCheckpointProjection()
    {
    }

    public Guid SyncCheckpointId { get; private set; }
    public byte Direction { get; private set; }
    public Guid BranchId { get; private set; }
    public string StreamName { get; private set; } = string.Empty;
    public long? LastAcknowledgedSequence { get; private set; }
    public Guid? LastAcknowledgedMessageId { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
}
