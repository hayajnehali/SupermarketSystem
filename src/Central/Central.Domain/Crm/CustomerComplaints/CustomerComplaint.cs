using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Crm.CustomerComplaints;

public enum CustomerComplaintCategory : byte { ProductQuality = 1, MissingOrIncorrectItems = 2, DeliveryOrPickup = 3, PaymentOrRefund = 4, OrderCancellation = 5, CustomerService = 6, Other = 7 }
public enum CustomerComplaintStatus : byte { New = 1, Assigned = 2, InProgress = 3, WaitingCustomer = 4, Resolved = 5, Closed = 6 }
public enum ComplaintActionType : byte { Note = 1, StatusChanged = 2, Contacted = 3, Resolved = 4, Reopened = 5, Closed = 6 }

/// <summary>
/// سجل تعيين مسؤول الشكوى؛ يحفظ تاريخ الإسناد وإلغاء الإسناد ويسمح بتعيين نشط واحد فقط.
/// </summary>
public sealed class ComplaintAssignment : EntityBase
{
    private ComplaintAssignment() { }
    public Guid AssignedEmployeeId { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public DateTime? UnassignedAtUtc { get; private set; }
    public string? AssignmentReason { get; private set; }
    internal static ComplaintAssignment Create(Guid employeeId, Guid actorId, DateTime atUtc, string? reason)
    {
        if (employeeId == Guid.Empty || actorId == Guid.Empty) throw new ArgumentException("Employee and actor identities are required.");
        EnsureUtc(atUtc, nameof(atUtc)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new ComplaintAssignment { AssignedEmployeeId = employeeId, AssignedByUserId = actorId, AssignedAtUtc = atUtc, AssignmentReason = reason };
    }
    internal void Unassign(DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc)); if (UnassignedAtUtc.HasValue) throw new InvalidOperationException("Assignment is already closed.");
        if (atUtc <= AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        UnassignedAtUtc = atUtc;
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// إجراء شكوى append-only؛ يحتفظ بالفاعل والوقت والحالة السابقة والجديدة دون تعديل الإجراءات السابقة.
/// </summary>
public sealed class ComplaintAction : EntityBase
{
    private ComplaintAction() { }
    public Guid? ComplaintAssignmentId { get; private set; }
    public ComplaintActionType ActionType { get; private set; }
    public string ActionDescription { get; private set; } = string.Empty;
    public CustomerComplaintStatus? PreviousStatus { get; private set; }
    public CustomerComplaintStatus? NewStatus { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    internal static ComplaintAction Create(Guid? assignmentId, ComplaintActionType type, string description,
        CustomerComplaintStatus? previous, CustomerComplaintStatus? next, Guid actorId, DateTime atUtc)
    {
        if (assignmentId == Guid.Empty || actorId == Guid.Empty) throw new ArgumentException("Optional assignment and actor identities must be valid.");
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        ArgumentException.ThrowIfNullOrWhiteSpace(description); if (description.Length > 2000) throw new ArgumentOutOfRangeException(nameof(description));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new ComplaintAction { ComplaintAssignmentId = assignmentId, ActionType = type, ActionDescription = description,
            PreviousStatus = previous, NewStatus = next, ActorUserId = actorId, OccurredAtUtc = atUtc };
    }
}

/// <summary>
/// جذر شكوى العميل المركزي؛ يدير الإسناد والحالات وسجل الإجراءات مع حفظ تاريخ المسؤولين والتواصل.
/// </summary>
public sealed class CustomerComplaint : AggregateRoot
{
    private readonly List<ComplaintAssignment> _assignments = [];
    private readonly List<ComplaintAction> _actions = [];
    private CustomerComplaint() { }
    public string ComplaintNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public Guid? RelatedOrderId { get; private set; }
    public CustomerComplaintCategory Category { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public CustomerComplaintStatus Status { get; private set; } = CustomerComplaintStatus.New;
    public DateTime? ClosedAtUtc { get; private set; }
    public IReadOnlyCollection<ComplaintAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<ComplaintAction> Actions => _actions.AsReadOnly();
    public ComplaintAssignment? ActiveAssignment => _assignments.SingleOrDefault(x => !x.UnassignedAtUtc.HasValue);

    public static CustomerComplaint Create(string number, Guid customerId, Guid? relatedOrderId, CustomerComplaintCategory category,
        string description, Guid createdByUserId, DateTime createdAtUtc)
    {
        EnsureRequiredText(number, 50, nameof(number)); EnsureIdentity(customerId, nameof(customerId));
        if (relatedOrderId == Guid.Empty) throw new ArgumentException("Related order identity cannot be empty when supplied.", nameof(relatedOrderId));
        if (!Enum.IsDefined(category)) throw new ArgumentOutOfRangeException(nameof(category));
        EnsureRequiredText(description, 2000, nameof(description)); EnsureIdentity(createdByUserId, nameof(createdByUserId)); EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new CustomerComplaint { ComplaintNumber = number, CustomerId = customerId, RelatedOrderId = relatedOrderId,
            Category = category, Description = description, CreatedByUserId = createdByUserId, CreatedAtUtc = createdAtUtc };
    }
    public void Assign(Guid employeeId, Guid actorUserId, DateTime atUtc, string? reason = null)
    {
        EnsureNotClosed(); EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        var assignment = ComplaintAssignment.Create(employeeId, actorUserId, atUtc, reason);
        var previous = ActiveAssignment;
        if (previous is not null && atUtc <= previous.AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        var action = ComplaintAction.Create(assignment.Id, ComplaintActionType.StatusChanged, "Complaint assigned.", Status,
            CustomerComplaintStatus.Assigned, actorUserId, atUtc);
        previous?.Unassign(atUtc);
        _assignments.Add(assignment); _actions.Add(action); Status = CustomerComplaintStatus.Assigned;
    }
    public void AddNote(string note, Guid actorUserId, DateTime atUtc)
        => AddAction(ComplaintActionType.Note, note, actorUserId, atUtc);
    public void RecordContact(string description, Guid actorUserId, DateTime atUtc)
        => AddAction(ComplaintActionType.Contacted, description, actorUserId, atUtc);
    public void BeginWork(Guid actorUserId, DateTime atUtc)
    {
        if (Status != CustomerComplaintStatus.Assigned) throw new InvalidOperationException("Only an assigned complaint can enter progress.");
        ChangeStatus(CustomerComplaintStatus.InProgress, ComplaintActionType.StatusChanged, "Complaint work started.", actorUserId, atUtc);
    }
    public void WaitForCustomer(string reason, Guid actorUserId, DateTime atUtc)
    {
        if (Status != CustomerComplaintStatus.InProgress) throw new InvalidOperationException("Only an in-progress complaint can wait for the customer.");
        ChangeStatus(CustomerComplaintStatus.WaitingCustomer, ComplaintActionType.StatusChanged, reason, actorUserId, atUtc);
    }
    public void Resume(Guid actorUserId, DateTime atUtc)
    {
        if (Status != CustomerComplaintStatus.WaitingCustomer) throw new InvalidOperationException("Complaint is not waiting for the customer.");
        ChangeStatus(CustomerComplaintStatus.InProgress, ComplaintActionType.StatusChanged, "Customer response received.", actorUserId, atUtc);
    }
    public void Resolve(string resolution, Guid actorUserId, DateTime atUtc)
    {
        if (Status is not (CustomerComplaintStatus.InProgress or CustomerComplaintStatus.WaitingCustomer))
            throw new InvalidOperationException("Only an active complaint can be resolved.");
        ChangeStatus(CustomerComplaintStatus.Resolved, ComplaintActionType.Resolved, resolution, actorUserId, atUtc);
    }
    public void Close(Guid actorUserId, DateTime atUtc)
    {
        if (Status != CustomerComplaintStatus.Resolved) throw new InvalidOperationException("Only a resolved complaint can be closed.");
        ChangeStatus(CustomerComplaintStatus.Closed, ComplaintActionType.Closed, "Complaint closed.", actorUserId, atUtc);
        ClosedAtUtc = atUtc;
    }
    public void Reopen(string reason, Guid actorUserId, DateTime atUtc)
    {
        if (Status is not (CustomerComplaintStatus.Resolved or CustomerComplaintStatus.Closed))
            throw new InvalidOperationException("Only a resolved or closed complaint can be reopened.");
        var next = ActiveAssignment is null ? CustomerComplaintStatus.New : CustomerComplaintStatus.Assigned;
        ChangeStatus(next, ComplaintActionType.Reopened, reason, actorUserId, atUtc);
        ClosedAtUtc = null;
    }
    private void AddAction(ComplaintActionType type, string description, Guid actorId, DateTime atUtc)
    {
        EnsureNotClosed(); EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < CreatedAtUtc || (_actions.Count > 0 && atUtc < _actions[^1].OccurredAtUtc)) throw new ArgumentOutOfRangeException(nameof(atUtc));
        _actions.Add(ComplaintAction.Create(ActiveAssignment?.Id, type, description, null, null, actorId, atUtc));
    }
    private void ChangeStatus(CustomerComplaintStatus next, ComplaintActionType type, string description, Guid actorId, DateTime atUtc, Guid? assignmentId = null)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < CreatedAtUtc || (_actions.Count > 0 && atUtc < _actions[^1].OccurredAtUtc)) throw new ArgumentOutOfRangeException(nameof(atUtc));
        var action = ComplaintAction.Create(assignmentId ?? ActiveAssignment?.Id, type, description, Status, next, actorId, atUtc);
        _actions.Add(action); Status = next;
    }
    private void EnsureNotClosed() { if (Status == CustomerComplaintStatus.Closed) throw new InvalidOperationException("A closed complaint must be reopened before modification."); }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
