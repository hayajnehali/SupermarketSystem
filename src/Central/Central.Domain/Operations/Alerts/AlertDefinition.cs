using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.Alerts;

/// <summary>
/// مستويات أهمية التنبيه المركزي.
/// </summary>
public enum AlertImportance : byte { Info = 1, Low = 2, Medium = 3, High = 4, Critical = 5 }
/// <summary>
/// قنوات تسليم التنبيه المسموح بها.
/// </summary>
public enum AlertDeliveryChannel : byte { InApp = 1, Email = 2, MobilePush = 3 }
/// <summary>
/// حالات واقعة التنبيه.
/// </summary>
public enum AlertEventStatus : byte { New = 1, Assigned = 2, Acknowledged = 3, Resolved = 4, Closed = 5 }
/// <summary>
/// نتائج محاولة تسليم التنبيه.
/// </summary>
public enum AlertDeliveryStatus : byte { Sent = 1, Failed = 2 }
/// <summary>
/// أنواع إجراء المتابعة على تنبيه مستلم.
/// </summary>
public enum AlertActionType : byte { Note = 1, FollowUp = 2, Escalated = 3, Resolved = 4 }

/// <summary>
/// محاولة إرسال نهائية محفوظة ضمن مستلم واقعة التنبيه.
/// </summary>
public sealed class AlertDelivery : EntityBase
{
    private AlertDelivery() { }
    public AlertDeliveryChannel Channel { get; private set; }
    public int AttemptNumber { get; private set; }
    public DateTime AttemptedAtUtc { get; private set; }
    public AlertDeliveryStatus Status { get; private set; }
    public bool IsTerminalFailure { get; private set; }
    public DateTime? DeliveredAtUtc { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReason { get; private set; }
    internal static AlertDelivery Create(AlertDeliveryChannel channel, int attempt, DateTime atUtc, AlertDeliveryStatus status, bool terminal, DateTime? deliveredAtUtc, string? providerReference, string? failure)
    {
        if (!Enum.IsDefined(channel) || !Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(channel)); if (attempt <= 0) throw new ArgumentOutOfRangeException(nameof(attempt)); Utc(atUtc);
        if (terminal && status != AlertDeliveryStatus.Failed) throw new ArgumentException("Only a failed attempt can be terminal.", nameof(terminal));
        if (status == AlertDeliveryStatus.Sent ? !deliveredAtUtc.HasValue || deliveredAtUtc.Value.Kind != DateTimeKind.Utc || deliveredAtUtc < atUtc : deliveredAtUtc.HasValue) throw new ArgumentException("Delivery timestamp must match the final attempt outcome.", nameof(deliveredAtUtc));
        if (providerReference?.Length > 150 || failure?.Length > 500) throw new ArgumentOutOfRangeException(nameof(providerReference));
        if (status == AlertDeliveryStatus.Failed && string.IsNullOrWhiteSpace(failure)) throw new ArgumentException("Failure reason is required for failed attempts.", nameof(failure));
        return new() { Channel = channel, AttemptNumber = attempt, AttemptedAtUtc = atUtc, Status = status, IsTerminalFailure = terminal, DeliveredAtUtc = deliveredAtUtc, ProviderReference = providerReference, FailureReason = failure };
    }
    private static void Utc(DateTime v) { if (v.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(v)); }
}

/// <summary>
/// إجراء لاحق موثق بعد إقرار مستلم التنبيه به.
/// </summary>
public sealed class AlertAction : EntityBase
{
    private AlertAction() { }
    public AlertActionType Type { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid RecordedByUserId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    internal static AlertAction Create(AlertActionType type, string description, Guid actor, DateTime atUtc)
    { if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); ArgumentException.ThrowIfNullOrWhiteSpace(description); if (description.Length > 1500) throw new ArgumentOutOfRangeException(nameof(description)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { Type = type, Description = description.Trim(), RecordedByUserId = actor, RecordedAtUtc = atUtc }; }
}

/// <summary>
/// إقرار واحد من مستلم حول واقعة تنبيه مع سجل الإجراءات.
/// </summary>
public sealed class AlertAcknowledgement : EntityBase
{
    private readonly List<AlertAction> _actions = [];
    private AlertAcknowledgement() { }
    public Guid AcknowledgedByUserId { get; private set; }
    public DateTime AcknowledgedAtUtc { get; private set; }
    public string? Note { get; private set; }
    public IReadOnlyCollection<AlertAction> Actions => _actions.AsReadOnly();
    internal static AlertAcknowledgement Create(Guid actor, DateTime atUtc, string? note)
    { if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); if (note?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(note)); return new() { AcknowledgedByUserId = actor, AcknowledgedAtUtc = atUtc, Note = note }; }
    internal void AddAction(AlertActionType type, string description, Guid actor, DateTime atUtc)
    { if (atUtc < AcknowledgedAtUtc || (_actions.Count > 0 && atUtc < _actions[^1].RecordedAtUtc)) throw new ArgumentOutOfRangeException(nameof(atUtc)); _actions.Add(AlertAction.Create(type, description, actor, atUtc)); }
}

/// <summary>
/// مستلم محدد لواقعة التنبيه مع محاولات التسليم والإقرار.
/// </summary>
public sealed class AlertRecipient : EntityBase
{
    private readonly List<AlertDelivery> _deliveries = [];
    private AlertRecipient() { }
    public Guid EmployeeId { get; private set; }
    public string? AssignedRoleCode { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public AlertAcknowledgement? Acknowledgement { get; private set; }
    public IReadOnlyCollection<AlertDelivery> Deliveries => _deliveries.AsReadOnly();
    public bool IsResolved { get; private set; }
    internal static AlertRecipient Create(Guid employeeId, string? role, DateTime atUtc)
    { if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(employeeId)); if (role?.Length > 50) throw new ArgumentOutOfRangeException(nameof(role)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { EmployeeId = employeeId, AssignedRoleCode = role, AssignedAtUtc = atUtc }; }
    internal void AddDelivery(AlertDeliveryChannel channel, DateTime atUtc, AlertDeliveryStatus status, bool terminal, DateTime? deliveredAt, string? providerReference, string? failure)
    { if (Acknowledgement is not null) throw new InvalidOperationException("An acknowledged recipient cannot receive new delivery attempts."); var attempt = _deliveries.Where(x => x.Channel == channel).Select(x => x.AttemptNumber).DefaultIfEmpty(0).Max() + 1; _deliveries.Add(AlertDelivery.Create(channel, attempt, atUtc, status, terminal, deliveredAt, providerReference, failure)); }
    internal void Acknowledge(Guid actor, DateTime atUtc, string? note) { if (Acknowledgement is not null) throw new InvalidOperationException("Recipient can acknowledge the alert only once."); if (atUtc < AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Acknowledgement = AlertAcknowledgement.Create(actor, atUtc, note); }
    internal void Resolve() { if (Acknowledgement is null) throw new InvalidOperationException("Recipient must acknowledge before resolution."); IsResolved = true; }
    internal void AddAction(AlertActionType type, string description, Guid actor, DateTime atUtc) { if (Acknowledgement is null) throw new InvalidOperationException("Recipient must acknowledge before recording an action."); Acknowledgement.AddAction(type, description, actor, atUtc); if (type == AlertActionType.Resolved) IsResolved = true; }
}

/// <summary>
/// واقعة تنبيه ثابتة بمصدرها ولقطة أهميتها وقائمة المستلمين.
/// </summary>
public sealed class AlertEvent : EntityBase
{
    private readonly List<AlertRecipient> _recipients = [];
    private AlertEvent() { }
    public Guid EventKey { get; private set; }
    public string SourceEntityType { get; private set; } = string.Empty;
    public Guid? SourceEntityId { get; private set; }
    public Guid? BranchId { get; private set; }
    public AlertImportance ImportanceSnapshot { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public Guid CorrelationId { get; private set; }
    public AlertEventStatus Status { get; private set; }
    public IReadOnlyCollection<AlertRecipient> Recipients => _recipients.AsReadOnly();
    internal static AlertEvent Create(Guid eventKey, string sourceType, Guid? sourceId, Guid? branchId, AlertImportance importance, string title, string description, DateTime atUtc, Guid correlationId)
    { if (eventKey == Guid.Empty || sourceId == Guid.Empty || branchId == Guid.Empty || correlationId == Guid.Empty) throw new ArgumentException("Optional and required event identities cannot be empty."); ArgumentException.ThrowIfNullOrWhiteSpace(sourceType); ArgumentException.ThrowIfNullOrWhiteSpace(title); ArgumentException.ThrowIfNullOrWhiteSpace(description); if (sourceType.Length > 80 || title.Length > 200 || description.Length > 1500) throw new ArgumentOutOfRangeException(nameof(title)); if (!Enum.IsDefined(importance)) throw new ArgumentOutOfRangeException(nameof(importance)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { EventKey = eventKey, SourceEntityType = sourceType, SourceEntityId = sourceId, BranchId = branchId, ImportanceSnapshot = importance, Title = title, Description = description, CreatedAtUtc = atUtc, CorrelationId = correlationId, Status = AlertEventStatus.New }; }
    internal AlertRecipient AddRecipient(Guid employeeId, string? role, DateTime atUtc) { if (Status is AlertEventStatus.Resolved or AlertEventStatus.Closed) throw new InvalidOperationException("A closed alert cannot receive new recipients."); if (_recipients.Any(x => x.EmployeeId == employeeId)) throw new InvalidOperationException("An employee can be assigned once per alert event."); var item = AlertRecipient.Create(employeeId, role, atUtc); _recipients.Add(item); Status = AlertEventStatus.Assigned; return item; }
    internal AlertRecipient Recipient(Guid recipientId) => _recipients.SingleOrDefault(x => x.Id == recipientId) ?? throw new ArgumentException("Recipient does not belong to this alert event.", nameof(recipientId));
    internal void RefreshStatus() { if (_recipients.Count > 0 && _recipients.All(x => x.IsResolved)) Status = AlertEventStatus.Resolved; else if (_recipients.Any(x => x.Acknowledgement is not null)) Status = AlertEventStatus.Acknowledged; }
    internal void Close() { if (Status != AlertEventStatus.Resolved) throw new InvalidOperationException("Only a resolved alert can be closed."); Status = AlertEventStatus.Closed; }
}

/// <summary>
/// جذر تعريف تنبيه مركزي يملك الوقائع ومتابعة مستلميها دون تخزين شيفرة تنفيذية.
/// </summary>
public sealed class AlertDefinition : AggregateRoot
{
    private readonly List<AlertEvent> _events = [];
    private readonly List<AlertDeliveryChannel> _channels = [];
    private AlertDefinition() { }
    public string AlertCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public AlertImportance Importance { get; private set; }
    public bool IsActive { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<AlertEvent> Events => _events.AsReadOnly();
    public IReadOnlyCollection<AlertDeliveryChannel> DeliveryChannels => _channels.AsReadOnly();
    public static AlertDefinition Create(string code, string name, AlertImportance importance, IEnumerable<AlertDeliveryChannel> channels, Guid actor)
    { ArgumentException.ThrowIfNullOrWhiteSpace(code); ArgumentException.ThrowIfNullOrWhiteSpace(name); if (code.Length > 80 || name.Length > 150) throw new ArgumentOutOfRangeException(nameof(code)); if (!Enum.IsDefined(importance)) throw new ArgumentOutOfRangeException(nameof(importance)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); ArgumentNullException.ThrowIfNull(channels); var values = channels.ToArray(); if (values.Length == 0 || values.Any(x => !Enum.IsDefined(x)) || values.Distinct().Count() != values.Length) throw new ArgumentException("At least one unique supported delivery channel is required.", nameof(channels)); var result = new AlertDefinition { AlertCode = code, Name = name, Importance = importance, CreatedByUserId = actor, IsActive = true }; result._channels.AddRange(values); return result; }
    public AlertEvent RecordEvent(Guid eventKey, string sourceType, Guid? sourceId, Guid? branchId, string title, string description, DateTime atUtc, Guid correlationId)
    { if (!IsActive) throw new InvalidOperationException("Inactive alert definitions cannot record events."); if (_events.Any(x => x.EventKey == eventKey)) throw new InvalidOperationException("Event key has already been recorded."); var item = AlertEvent.Create(eventKey, sourceType, sourceId, branchId, Importance, title, description, atUtc, correlationId); _events.Add(item); return item; }
    public AlertRecipient AssignRecipient(Guid eventId, Guid employeeId, string? role, DateTime atUtc) => Event(eventId).AddRecipient(employeeId, role, atUtc);
    public void RecordDelivery(Guid eventId, Guid recipientId, AlertDeliveryChannel channel, DateTime atUtc, AlertDeliveryStatus status, bool terminalFailure, DateTime? deliveredAtUtc = null, string? providerReference = null, string? failureReason = null)
    { if (!_channels.Contains(channel)) throw new InvalidOperationException("Delivery channel is not enabled for this alert definition."); var recipient = Event(eventId).Recipient(recipientId); recipient.AddDelivery(channel, atUtc, status, terminalFailure, deliveredAtUtc, providerReference, failureReason); }
    public void Acknowledge(Guid eventId, Guid recipientId, Guid actor, DateTime atUtc, string? note = null)
    { var item = Event(eventId); item.Recipient(recipientId).Acknowledge(actor, atUtc, note); item.RefreshStatus(); }
    public void RecordAction(Guid eventId, Guid recipientId, AlertActionType type, string description, Guid actor, DateTime atUtc)
    { var item = Event(eventId); item.Recipient(recipientId).AddAction(type, description, actor, atUtc); item.RefreshStatus(); }
    public void CloseEvent(Guid eventId) { var item = Event(eventId); if (item.Status != AlertEventStatus.Resolved) throw new InvalidOperationException("Only a resolved alert event can be closed."); item.Close(); }
    public void Deactivate(DateTime atUtc) { if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); IsActive = false; UpdatedAtUtc = atUtc; }
    private AlertEvent Event(Guid id) => _events.SingleOrDefault(x => x.Id == id) ?? throw new ArgumentException("Event does not belong to this definition.", nameof(id));
}
