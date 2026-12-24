namespace Branch.Infrastructure.Alerts.Persistence;

/// <summary>
/// يسجّل حدث التنبيه المحلي المنشأ في الفرع مع مفتاح المصدر الفريد وحالة التنبيه.
/// </summary>
public sealed class BranchAlertEventProjection
{
    private BranchAlertEventProjection()
    {
    }

    public Guid AlertEventId { get; private set; }
    public Guid EventKey { get; private set; }
    public Guid AlertDefinitionId { get; private set; }
    public string SourceEntityType { get; private set; } = string.Empty;
    public Guid? SourceEntityId { get; private set; }
    public Guid? BranchId { get; private set; }
    public byte ImportanceSnapshot { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public byte AlertStatus { get; private set; }
    public Guid CorrelationId { get; private set; }
}
