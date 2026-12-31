using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.FulfillmentTasks;

/// <summary>
/// أنواع مهام تجهيز الطلب وتسليمه.
/// </summary>
public enum FulfillmentTaskType : byte { Picking = 1, Delivery = 2, Pickup = 3 }
/// <summary>
/// حالات مهمة تنفيذ الطلب.
/// </summary>
public enum FulfillmentTaskStatus : byte { Assigned = 1, InProgress = 2, Blocked = 3, Completed = 4, Cancelled = 5 }
/// <summary>
/// أنواع مشكلة تنفيذ التجهيز المبلغ عنها من الفرع.
/// </summary>
public enum FulfillmentExceptionType : byte { Unavailable = 1, Damaged = 2, BarcodeMismatch = 3, Other = 4 }
/// <summary>
/// نتيجة قرار معالجة مشكلة تنفيذ الطلب.
/// </summary>
public enum FulfillmentExceptionOutcome : byte { RemoveAffectedQuantity = 1, ContinueAvailableQuantity = 2 }
/// <summary>
/// الحالات المركزية لطلب استثناء تجهيز أو توافر بند.
/// </summary>
public enum FulfillmentExceptionStatus : byte { Submitted = 1, UnderCentralReview = 2, Resolved = 3 }

/// <summary>
/// حالة تنفيذ مهمة التقاط أو توصيل واحدة لطلب مؤكد.
/// </summary>
public sealed class FulfillmentTask : AggregateRoot
{
    private readonly List<FulfillmentException> _exceptions = [];
    private readonly List<DeliveryShiftCoordinator> _coordinators = [];
    private FulfillmentTask() { }
    public Guid OrderId { get; private set; }
    public Guid BranchId { get; private set; }
    public FulfillmentTaskType Type { get; private set; }
    public FulfillmentTaskStatus Status { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public IReadOnlyCollection<FulfillmentException> Exceptions => _exceptions.AsReadOnly();
    public IReadOnlyCollection<DeliveryShiftCoordinator> Coordinators => _coordinators.AsReadOnly();
    public static FulfillmentTask Assign(Guid orderId, Guid branchId, FulfillmentTaskType type, DateTime atUtc)
    { if (orderId == Guid.Empty || branchId == Guid.Empty) throw new ArgumentException("Order and branch identities are required."); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); EnsureUtc(atUtc); return new() { OrderId = orderId, BranchId = branchId, Type = type, Status = FulfillmentTaskStatus.Assigned, AssignedAtUtc = atUtc }; }
    public void Start() { if (Status != FulfillmentTaskStatus.Assigned) throw new InvalidOperationException("Only assigned tasks can start."); Status = FulfillmentTaskStatus.InProgress; }
    public void Block() { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active tasks can be blocked."); Status = FulfillmentTaskStatus.Blocked; }
    public void Resume() { if (Status != FulfillmentTaskStatus.Blocked) throw new InvalidOperationException("Only blocked tasks can resume."); Status = FulfillmentTaskStatus.InProgress; }
    public void Complete(DateTime atUtc) { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active tasks can complete."); EnsureUtc(atUtc); if (atUtc < AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = FulfillmentTaskStatus.Completed; CompletedAtUtc = atUtc; }
    public void Cancel() { if (Status is FulfillmentTaskStatus.Completed or FulfillmentTaskStatus.Cancelled) throw new InvalidOperationException("Task is already final."); Status = FulfillmentTaskStatus.Cancelled; }
    public FulfillmentException ReportException(Guid orderLineId, FulfillmentExceptionType type, decimal quantity, Guid employeeId, DateTime atUtc, string? description)
    { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active fulfillment tasks can report exceptions."); if (_exceptions.Any(x => x.OrderLineId == orderLineId && x.Status != FulfillmentExceptionStatus.Resolved)) throw new InvalidOperationException("An unresolved exception already exists for this order line."); var item = FulfillmentException.Create(Id, orderLineId, type, quantity, employeeId, atUtc, description); _exceptions.Add(item); Status = FulfillmentTaskStatus.Blocked; return item; }
    public void ResolveException(Guid exceptionId, FulfillmentExceptionOutcome outcome, decimal quantity, Guid actor, DateTime atUtc, string reason)
    { var item = _exceptions.SingleOrDefault(x => x.Id == exceptionId) ?? throw new ArgumentException("Exception does not belong to this task.", nameof(exceptionId)); item.Decide(outcome, quantity, actor, atUtc, reason); if (_exceptions.All(x => x.Status == FulfillmentExceptionStatus.Resolved) && Status == FulfillmentTaskStatus.Blocked) Status = FulfillmentTaskStatus.InProgress; }
    public void AssignCoordinator(Guid employeeId, DateTime atUtc) { if (Type != FulfillmentTaskType.Delivery || Status is FulfillmentTaskStatus.Completed or FulfillmentTaskStatus.Cancelled) throw new InvalidOperationException("Only active delivery tasks can assign coordinators."); if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(employeeId)); EnsureUtc(atUtc); if (_coordinators.Any(x => x.EmployeeId == employeeId && x.EndedAtUtc is null)) throw new InvalidOperationException("Employee already coordinates this task."); foreach (var active in _coordinators.Where(x => x.EndedAtUtc is null)) active.End(atUtc); _coordinators.Add(DeliveryShiftCoordinator.Create(employeeId, atUtc)); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// مشكلة تنفيذية أبلغ بها الفرع وتتطلب قراراً مركزياً قبل استئناف المهمة.
/// </summary>
public sealed class FulfillmentException : EntityBase
{
    private readonly List<FulfillmentExceptionDecisionLine> _lines = [];
    private FulfillmentException() { }
    public Guid TaskId { get; private set; }
    public Guid OrderLineId { get; private set; }
    public FulfillmentExceptionType Type { get; private set; }
    public decimal AffectedQuantity { get; private set; }
    public Guid ReportedByEmployeeId { get; private set; }
    public DateTime ReportedAtUtc { get; private set; }
    public string? Description { get; private set; }
    public FulfillmentExceptionStatus Status { get; private set; }
    public IReadOnlyCollection<FulfillmentExceptionDecisionLine> Decisions => _lines.AsReadOnly();
    internal static FulfillmentException Create(Guid taskId, Guid lineId, FulfillmentExceptionType type, decimal quantity, Guid employee, DateTime atUtc, string? description)
    { if (taskId == Guid.Empty || lineId == Guid.Empty || employee == Guid.Empty) throw new ArgumentException("Task, line and employee identities are required."); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (description?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(description)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { TaskId = taskId, OrderLineId = lineId, Type = type, AffectedQuantity = quantity, ReportedByEmployeeId = employee, ReportedAtUtc = atUtc, Description = description, Status = FulfillmentExceptionStatus.UnderCentralReview }; }
    internal void Decide(FulfillmentExceptionOutcome outcome, decimal quantity, Guid actor, DateTime atUtc, string reason)
    { if (Status == FulfillmentExceptionStatus.Resolved) throw new InvalidOperationException("Exception is already resolved."); if (!Enum.IsDefined(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome)); if (quantity <= 0 || quantity > AffectedQuantity) throw new ArgumentOutOfRangeException(nameof(quantity)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc || atUtc < ReportedAtUtc) throw new ArgumentException("Decision timestamp must be UTC and after report.", nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason)); _lines.Add(new FulfillmentExceptionDecisionLine(outcome, quantity, reason)); Status = FulfillmentExceptionStatus.Resolved; }
}

/// <summary>
/// نتيجة وكمية القرار المركزي لمشكلة تنفيذ واحدة.
/// </summary>
public sealed class FulfillmentExceptionDecisionLine : EntityBase
{
    internal FulfillmentExceptionDecisionLine(FulfillmentExceptionOutcome outcome, decimal quantity, string reason) { Outcome = outcome; Quantity = quantity; Reason = reason; }
    private FulfillmentExceptionDecisionLine() { }
    public FulfillmentExceptionOutcome Outcome { get; private set; }
    public decimal Quantity { get; private set; }
    public string Reason { get; private set; } = string.Empty;
}

/// <summary>
/// تاريخ فترات إسناد منسق وردية توصيل إلى مهمة واحدة.
/// </summary>
public sealed class DeliveryShiftCoordinator : EntityBase
{
    private DeliveryShiftCoordinator() { }
    public Guid EmployeeId { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? EndedAtUtc { get; private set; }
    internal static DeliveryShiftCoordinator Create(Guid employeeId, DateTime atUtc) => new() { EmployeeId = employeeId, StartedAtUtc = atUtc };
    internal void End(DateTime atUtc) { if (EndedAtUtc.HasValue) throw new InvalidOperationException("Coordinator assignment already ended."); if (atUtc < StartedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); EndedAtUtc = atUtc; }
}
