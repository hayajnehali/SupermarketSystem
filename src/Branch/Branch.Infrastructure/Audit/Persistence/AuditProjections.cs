namespace Branch.Infrastructure.Audit.Persistence;

/// <summary>
/// يسجّل قيد التدقيق المحلي للفرع مع نوع الفاعل والمصدر والنتيجة.
/// </summary>
public sealed class BranchAuditEntryProjection
{
    private BranchAuditEntryProjection()
    {
    }

    public Guid AuditEntryId { get; private set; }
    public byte ActorType { get; private set; }
    public Guid? ActorId { get; private set; }
    public string ActionCode { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public Guid? EntityId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public Guid CorrelationId { get; private set; }
    public byte Source { get; private set; }
    public byte Outcome { get; private set; }
}

/// <summary>
/// يسجّل تفاصيل تغيير الحقول لقيد تدقيق محلي مع بيان الحقول الحساسة الممحوة.
/// </summary>
public sealed class BranchAuditChangeDetailProjection
{
    private BranchAuditChangeDetailProjection()
    {
    }

    public Guid AuditChangeDetailId { get; private set; }
    public Guid AuditEntryId { get; private set; }
    public string FieldName { get; private set; } = string.Empty;
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public bool IsSensitiveRedacted { get; private set; }
}

/// <summary>
/// يسجّل حدثاً أمنياً محلياً منشأً في الفرع مع شدته وحالة مراجعته.
/// </summary>
public sealed class BranchSecurityEventProjection
{
    private BranchSecurityEventProjection()
    {
    }

    public Guid SecurityEventId { get; private set; }
    public byte EventType { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid? BranchId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string DetectionRuleCode { get; private set; } = string.Empty;
    public byte Severity { get; private set; }
    public string? Details { get; private set; }
    public byte Source { get; private set; }
    public byte ReviewStatus { get; private set; }
    public Guid CorrelationId { get; private set; }
}
