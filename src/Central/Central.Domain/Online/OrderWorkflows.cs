using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online;

/// <summary>
/// نتيجة قرار مركزي بطلب إلغاء طلب إلكتروني.
/// </summary>
public enum OrderCancellationDecisionType : byte { Approve = 1, Reject = 2 }
/// <summary>
/// مآل بضاعة بند الطلب عند الموافقة على الإلغاء.
/// </summary>
public enum OrderLineCancellationDisposition : byte { AwaitBranchReturnInspection = 1, ReturnToSellableAfterInspection = 2, Quarantine = 3, OtherApprovedDisposition = 4 }
/// <summary>
/// أنواع رسائل متابعة الطلب للعميل.
/// </summary>
public enum OrderNotificationType : byte { OrderConfirmed = 1, Preparing = 2, ReadyForPickup = 3, OutForDelivery = 4, Delivered = 5, PickupCompleted = 6, Cancelled = 7 }
/// <summary>
/// قنوات إرسال إشعار الطلب المسموح بها.
/// </summary>
public enum OrderNotificationChannel : byte { Website = 1, Email = 2 }
/// <summary>
/// حالة تسليم إشعار الطلب.
/// </summary>
public enum OrderNotificationStatus : byte { Pending = 1, Sent = 2, Failed = 3 }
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
/// قرار كمية وإجراء محدد لسطر يتأثر بإلغاء طلب بعد بدء التجهيز.
/// </summary>
public sealed class OrderCancellationDecisionLine : EntityBase
{
    private OrderCancellationDecisionLine() { }
    public Guid OrderLineId { get; private set; }
    public OrderLineCancellationDisposition Disposition { get; private set; }
    public decimal Quantity { get; private set; }
    public string? Reason { get; private set; }
    internal static OrderCancellationDecisionLine Create(Guid lineId, OrderLineCancellationDisposition disposition, decimal quantity, string? reason)
    { if (lineId == Guid.Empty) throw new ArgumentException("Order line identity is required.", nameof(lineId)); if (!Enum.IsDefined(disposition)) throw new ArgumentOutOfRangeException(nameof(disposition)); if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason)); return new() { OrderLineId = lineId, Disposition = disposition, Quantity = quantity, Reason = reason }; }
}

/// <summary>
/// قرار مركزي ثابت بطلب إلغاء مع نتائج بنود الطلب المتأثرة.
/// </summary>
public sealed class OrderCancellationDecision : EntityBase
{
    private readonly List<OrderCancellationDecisionLine> _lines = [];
    private OrderCancellationDecision() { }
    public OrderCancellationDecisionType Decision { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    public IReadOnlyCollection<OrderCancellationDecisionLine> Lines => _lines.AsReadOnly();
    internal static OrderCancellationDecision Create(OrderCancellationDecisionType decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, OrderLineCancellationDisposition Disposition, decimal Quantity, string? Reason)> lines)
    { if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision)); Required(reason, 1000, nameof(reason)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); Utc(atUtc); ArgumentNullException.ThrowIfNull(lines); var items = lines.ToArray(); if (items.Select(x => x.LineId).Distinct().Count() != items.Length) throw new ArgumentException("Order lines must be unique.", nameof(lines)); var result = new OrderCancellationDecision { Decision = decision, Reason = reason, DecidedByUserId = actor, DecidedAtUtc = atUtc }; if (decision == OrderCancellationDecisionType.Reject && items.Length > 0) throw new ArgumentException("Rejected cancellations cannot carry product disposition lines.", nameof(lines)); foreach (var item in items) result._lines.Add(OrderCancellationDecisionLine.Create(item.LineId, item.Disposition, item.Quantity, item.Reason)); return result; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// جذر طلب إلغاء مركزي يحفظ سبب الفرع وقرار الإلغاء الوحيد وسلامة بنود الطلب.
/// </summary>
public sealed class OrderCancellationRequest : AggregateRoot
{
    private OrderCancellationRequest() { }
    public Guid OrderId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public OrderCancellationDecision? Decision { get; private set; }
    public static OrderCancellationRequest Request(Guid orderId, Guid employeeId, DateTime atUtc, string reason)
    { if (orderId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Order and employee identities are required."); Utc(atUtc); Required(reason, 1000, nameof(reason)); return new() { OrderId = orderId, RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, Reason = reason }; }
    public OrderCancellationDecision Decide(OrderCancellationDecisionType decision, string reason, Guid actor, DateTime atUtc, IEnumerable<(Guid LineId, OrderLineCancellationDisposition Disposition, decimal Quantity, string? Reason)> lines)
    { if (Decision is not null) throw new InvalidOperationException("Cancellation request already has a final decision."); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var item = OrderCancellationDecision.Create(decision, reason, actor, atUtc, lines); Decision = item; return item; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// محاولة إرسال واحدة لإشعار عميل مرتبطة بتسلسل المحاولات.
/// </summary>
public sealed class NotificationDeliveryAttempt : EntityBase
{
    private NotificationDeliveryAttempt() { }
    public int AttemptNumber { get; private set; }
    public DateTime AttemptedAtUtc { get; private set; }
    public OrderNotificationStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReason { get; private set; }
    internal static NotificationDeliveryAttempt Create(int number, DateTime atUtc, OrderNotificationStatus status, string? provider, string? failure)
    { if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number)); if (status is not (OrderNotificationStatus.Sent or OrderNotificationStatus.Failed)) throw new ArgumentOutOfRangeException(nameof(status)); Utc(atUtc); if (provider?.Length > 150 || failure?.Length > 500) throw new ArgumentOutOfRangeException(nameof(provider)); if (status == OrderNotificationStatus.Failed && string.IsNullOrWhiteSpace(failure)) throw new ArgumentException("Failure reason is required.", nameof(failure)); return new() { AttemptNumber = number, AttemptedAtUtc = atUtc, Status = status, ProviderReference = provider, FailureReason = failure }; }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// إشعار ثابت لنوع وقناة ورسالة طلب إلكتروني مع محاولات التسليم.
/// </summary>
public sealed class OrderNotification : EntityBase
{
    private readonly List<NotificationDeliveryAttempt> _attempts = [];
    private OrderNotification() { }
    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderNotificationType Type { get; private set; }
    public OrderNotificationChannel Channel { get; private set; }
    public string? Subject { get; private set; }
    public string MessageReference { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public OrderNotificationStatus Status { get; private set; }
    public IReadOnlyCollection<NotificationDeliveryAttempt> Attempts => _attempts.AsReadOnly();
    internal static OrderNotification Create(Guid orderId, Guid customerId, OrderNotificationType type, OrderNotificationChannel channel, string? subject, string message, DateTime atUtc)
    { if (orderId == Guid.Empty || customerId == Guid.Empty) throw new ArgumentException("Order and customer identities are required."); if (!Enum.IsDefined(type) || !Enum.IsDefined(channel)) throw new ArgumentOutOfRangeException(nameof(type)); if (subject?.Length > 200) throw new ArgumentOutOfRangeException(nameof(subject)); Required(message, 300, nameof(message)); Utc(atUtc); return new() { OrderId = orderId, CustomerId = customerId, Type = type, Channel = channel, Subject = subject, MessageReference = message, CreatedAtUtc = atUtc, Status = OrderNotificationStatus.Pending }; }
    internal void RecordAttempt(DateTime atUtc, OrderNotificationStatus status, string? provider, string? failure) { if (Status is OrderNotificationStatus.Sent) throw new InvalidOperationException("Successful notification is final."); var attempt = NotificationDeliveryAttempt.Create(_attempts.Count + 1, atUtc, status, provider, failure); _attempts.Add(attempt); Status = status; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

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
    { if (orderId == Guid.Empty || branchId == Guid.Empty) throw new ArgumentException("Order and branch identities are required."); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); Utc(atUtc); return new() { OrderId = orderId, BranchId = branchId, Type = type, Status = FulfillmentTaskStatus.Assigned, AssignedAtUtc = atUtc }; }
    public void Start() { if (Status != FulfillmentTaskStatus.Assigned) throw new InvalidOperationException("Only assigned tasks can start."); Status = FulfillmentTaskStatus.InProgress; }
    public void Block() { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active tasks can be blocked."); Status = FulfillmentTaskStatus.Blocked; }
    public void Resume() { if (Status != FulfillmentTaskStatus.Blocked) throw new InvalidOperationException("Only blocked tasks can resume."); Status = FulfillmentTaskStatus.InProgress; }
    public void Complete(DateTime atUtc) { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active tasks can complete."); Utc(atUtc); if (atUtc < AssignedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = FulfillmentTaskStatus.Completed; CompletedAtUtc = atUtc; }
    public void Cancel() { if (Status is FulfillmentTaskStatus.Completed or FulfillmentTaskStatus.Cancelled) throw new InvalidOperationException("Task is already final."); Status = FulfillmentTaskStatus.Cancelled; }
    public FulfillmentException ReportException(Guid orderLineId, FulfillmentExceptionType type, decimal quantity, Guid employeeId, DateTime atUtc, string? description)
    { if (Status != FulfillmentTaskStatus.InProgress) throw new InvalidOperationException("Only active fulfillment tasks can report exceptions."); if (_exceptions.Any(x => x.OrderLineId == orderLineId && x.Status != FulfillmentExceptionStatus.Resolved)) throw new InvalidOperationException("An unresolved exception already exists for this order line."); var item = FulfillmentException.Create(Id, orderLineId, type, quantity, employeeId, atUtc, description); _exceptions.Add(item); Status = FulfillmentTaskStatus.Blocked; return item; }
    public void ResolveException(Guid exceptionId, FulfillmentExceptionOutcome outcome, decimal quantity, Guid actor, DateTime atUtc, string reason)
    { var item = _exceptions.SingleOrDefault(x => x.Id == exceptionId) ?? throw new ArgumentException("Exception does not belong to this task.", nameof(exceptionId)); item.Decide(outcome, quantity, actor, atUtc, reason); if (_exceptions.All(x => x.Status == FulfillmentExceptionStatus.Resolved) && Status == FulfillmentTaskStatus.Blocked) Status = FulfillmentTaskStatus.InProgress; }
    public void AssignCoordinator(Guid employeeId, DateTime atUtc) { if (Type != FulfillmentTaskType.Delivery || Status is FulfillmentTaskStatus.Completed or FulfillmentTaskStatus.Cancelled) throw new InvalidOperationException("Only active delivery tasks can assign coordinators."); if (employeeId == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(employeeId)); Utc(atUtc); if (_coordinators.Any(x => x.EmployeeId == employeeId && x.EndedAtUtc is null)) throw new InvalidOperationException("Employee already coordinates this task."); foreach (var active in _coordinators.Where(x => x.EndedAtUtc is null)) active.End(atUtc); _coordinators.Add(DeliveryShiftCoordinator.Create(employeeId, atUtc)); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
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
