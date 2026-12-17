using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.Maintenance;

/// <summary>
/// أنواع الأصول القابلة للصيانة في الفروع.
/// </summary>
public enum MaintainableAssetType : byte { PosDevice = 1, Printer = 2, Scale = 3, NetworkDevice = 4, Refrigerator = 5, Other = 6 }
/// <summary>
/// حالات الأصل المسجل للصيانة.
/// </summary>
public enum MaintainableAssetStatus : byte { Active = 1, OutOfService = 2, Retired = 3 }
/// <summary>
/// درجة استعجال طلب الصيانة.
/// </summary>
public enum MaintenanceUrgency : byte { Low = 1, Normal = 2, High = 3, Critical = 4 }
/// <summary>
/// حالات معالجة طلب الصيانة المركزي.
/// </summary>
public enum MaintenanceRequestStatus : byte { Submitted = 1, UnderReview = 2, Assigned = 3, InProgress = 4, AwaitingBranchConfirmation = 5, AwaitingCentralReview = 6, Closed = 7, Rejected = 8 }
/// <summary>
/// حالات إسناد فني الصيانة.
/// </summary>
public enum MaintenanceAssignmentStatus : byte { Assigned = 1, Reassigned = 2, Completed = 3, Cancelled = 4 }
/// <summary>
/// أنواع مستندات طلب الصيانة.
/// </summary>
public enum MaintenanceDocumentType : byte { FaultPhoto = 1, FaultVideo = 2, TechnicianReport = 3, Invoice = 4, Other = 5 }
/// <summary>
/// الأحداث المسجلة في تاريخ طلب الصيانة.
/// </summary>
public enum MaintenanceRequestEventType : byte { Submitted = 1, Reviewed = 2, Assigned = 3, Reassigned = 4, WorkReported = 5, BranchConfirmed = 6, CentralClosed = 7, Rejected = 8 }

/// <summary>
/// جذر سجل أصل صيانة مركزي مع حالة تفعيله وموقعه في الفرع.
/// </summary>
public sealed class MaintainableAsset : AggregateRoot
{
    private MaintainableAsset() { }
    public Guid BranchId { get; private set; }
    public string AssetCode { get; private set; } = string.Empty;
    public MaintainableAssetType Type { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string LocationDescription { get; private set; } = string.Empty;
    public MaintainableAssetStatus Status { get; private set; }
    public DateTime RegisteredAtUtc { get; private set; }
    public static MaintainableAsset Register(Guid branchId, string code, MaintainableAssetType type, string name, string location, DateTime atUtc)
    { if (branchId == Guid.Empty) throw new ArgumentException("Branch identity is required.", nameof(branchId)); Required(code, 50, nameof(code)); Required(name, 150, nameof(name)); Required(location, 300, nameof(location)); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); Utc(atUtc); return new() { BranchId = branchId, AssetCode = code, Type = type, Name = name, LocationDescription = location, RegisteredAtUtc = atUtc, Status = MaintainableAssetStatus.Active }; }
    public void SetOutOfService() { if (Status != MaintainableAssetStatus.Active) throw new InvalidOperationException("Only an active asset can be taken out of service."); Status = MaintainableAssetStatus.OutOfService; }
    public void Retire() { if (Status == MaintainableAssetStatus.Retired) throw new InvalidOperationException("Asset is already retired."); Status = MaintainableAssetStatus.Retired; }
    private static void Required(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}

/// <summary>
/// إسناد تاريخي لنطاق عمل فني أو مزود صيانة لطلب محدد.
/// </summary>
public sealed class MaintenanceAssignment : EntityBase
{
    private MaintenanceAssignment() { }
    public string? TechnicianName { get; private set; }
    public string? ServiceProviderName { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public string Scope { get; private set; } = string.Empty;
    public string PriorityCode { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public MaintenanceAssignmentStatus Status { get; private set; }
    internal static MaintenanceAssignment Create(string? technician, string? provider, Guid actor, DateTime assignedAt, string scope, string priority, string reason)
    { if (string.IsNullOrWhiteSpace(technician) && string.IsNullOrWhiteSpace(provider)) throw new ArgumentException("A technician or service provider is required."); if (technician?.Length > 150 || provider?.Length > 200) throw new ArgumentOutOfRangeException(nameof(technician)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); Utc(assignedAt); Required(scope, 1000, nameof(scope)); Required(priority, 30, nameof(priority)); Required(reason, 1000, nameof(reason)); return new() { TechnicianName = technician, ServiceProviderName = provider, AssignedByUserId = actor, AssignedAtUtc = assignedAt, Scope = scope, PriorityCode = priority, Reason = reason, Status = MaintenanceAssignmentStatus.Assigned }; }
    internal void Complete() { if (Status is MaintenanceAssignmentStatus.Completed or MaintenanceAssignmentStatus.Cancelled) throw new InvalidOperationException("Assignment is already final."); Status = MaintenanceAssignmentStatus.Completed; }
    internal void Cancel() { if (Status is MaintenanceAssignmentStatus.Completed or MaintenanceAssignmentStatus.Cancelled) throw new InvalidOperationException("Assignment is already final."); Status = MaintenanceAssignmentStatus.Cancelled; }
    private static void Required(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}

/// <summary>
/// تقرير فني يحفظ العمل والتكلفة ثم ينتظر تأكيد تشغيل الفرع.
/// </summary>
public sealed class MaintenanceWorkLog : EntityBase
{
    private MaintenanceWorkLog() { }
    public Guid AssignmentId { get; private set; }
    public string WorkDescription { get; private set; } = string.Empty;
    public decimal ActualCost { get; private set; }
    public DateTime TechnicianReportedAtUtc { get; private set; }
    public bool? BranchOperationalConfirmation { get; private set; }
    public Guid? ConfirmedByEmployeeId { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public Guid? ConfirmationOperationId { get; private set; }
    internal static MaintenanceWorkLog Create(Guid assignmentId, string description, decimal cost, DateTime atUtc)
    { if (assignmentId == Guid.Empty) throw new ArgumentException("Assignment identity is required.", nameof(assignmentId)); Required(description, 2000, nameof(description)); if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost)); Utc(atUtc); return new() { AssignmentId = assignmentId, WorkDescription = description, ActualCost = cost, TechnicianReportedAtUtc = atUtc }; }
    internal void ConfirmBranch(bool operational, Guid employeeId, DateTime atUtc, Guid operationId)
    { if (BranchOperationalConfirmation.HasValue) throw new InvalidOperationException("Branch confirmation is immutable."); if (employeeId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Employee and operation identities are required."); Utc(atUtc); if (atUtc < TechnicianReportedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); BranchOperationalConfirmation = operational; ConfirmedByEmployeeId = employeeId; ConfirmedAtUtc = atUtc; ConfirmationOperationId = operationId; }
    private static void Required(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}

/// <summary>
/// بيانات وصفية لمستند محفوظ خارج قاعدة البيانات ضمن طلب الصيانة.
/// </summary>
public sealed class MaintenanceDocument : EntityBase
{
    private MaintenanceDocument() { }
    public MaintenanceDocumentType Type { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public Guid UploadedByUserId { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }
    public byte[] DocumentHash { get; private set; } = [];
    internal static MaintenanceDocument Create(MaintenanceDocumentType type, string key, string name, string contentType, Guid actor, DateTime atUtc, ReadOnlySpan<byte> hash)
    { if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); Required(key, 500, nameof(key)); Required(name, 255, nameof(name)); Required(contentType, 100, nameof(contentType)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (hash.Length != 32) throw new ArgumentException("Document SHA-256 hash must contain 32 bytes.", nameof(hash)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { Type = type, StorageKey = key, OriginalFileName = name, ContentType = contentType, UploadedByUserId = actor, UploadedAtUtc = atUtc, DocumentHash = hash.ToArray() }; }
    private static void Required(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
}

/// <summary>
/// حدث غير قابل للتعديل في سجل طلب الصيانة.
/// </summary>
public sealed class MaintenanceRequestEvent : EntityBase
{
    private MaintenanceRequestEvent() { }
    public MaintenanceRequestEventType Type { get; private set; }
    public Guid ActorUserId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string? Notes { get; private set; }
    internal static MaintenanceRequestEvent Create(MaintenanceRequestEventType type, Guid actor, DateTime atUtc, string? notes) { if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (actor == Guid.Empty) throw new ArgumentException("Actor identity is required.", nameof(actor)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); if (notes?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes)); return new() { Type = type, ActorUserId = actor, OccurredAtUtc = atUtc, Notes = notes }; }
}

/// <summary>
/// جذر طلب صيانة مصدره الفرع؛ يملك الإسنادات والتقارير والمستندات والأحداث.
/// </summary>
public sealed class MaintenanceRequest : AggregateRoot
{
    private readonly List<MaintenanceAssignment> _assignments = [];
    private readonly List<MaintenanceWorkLog> _workLogs = [];
    private readonly List<MaintenanceDocument> _documents = [];
    private readonly List<MaintenanceRequestEvent> _events = [];
    private MaintenanceRequest() { }
    public Guid BranchId { get; private set; }
    public Guid? MaintainableAssetId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public string AssetDescription { get; private set; } = string.Empty;
    public string LocationDescription { get; private set; } = string.Empty;
    public string FaultDescription { get; private set; } = string.Empty;
    public MaintenanceUrgency Urgency { get; private set; }
    public MaintenanceRequestStatus Status { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public IReadOnlyCollection<MaintenanceAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<MaintenanceWorkLog> WorkLogs => _workLogs.AsReadOnly();
    public IReadOnlyCollection<MaintenanceDocument> Documents => _documents.AsReadOnly();
    public IReadOnlyCollection<MaintenanceRequestEvent> Events => _events.AsReadOnly();
    public static MaintenanceRequest Submit(Guid branchId, Guid? assetId, string number, string asset, string location, string fault, MaintenanceUrgency urgency, Guid employee, DateTime atUtc)
    { if (branchId == Guid.Empty || assetId == Guid.Empty || employee == Guid.Empty) throw new ArgumentException("Identity cannot be empty."); Required(number, 50, nameof(number)); Required(asset, 200, nameof(asset)); Required(location, 300, nameof(location)); Required(fault, 2000, nameof(fault)); if (!Enum.IsDefined(urgency)) throw new ArgumentOutOfRangeException(nameof(urgency)); Utc(atUtc); return new() { BranchId = branchId, MaintainableAssetId = assetId, RequestNumber = number, AssetDescription = asset, LocationDescription = location, FaultDescription = fault, Urgency = urgency, RequestedByEmployeeId = employee, RequestedAtUtc = atUtc, Status = MaintenanceRequestStatus.Submitted }; }
    public void Review() { EnsureStatus(MaintenanceRequestStatus.Submitted); Status = MaintenanceRequestStatus.UnderReview; }
    public MaintenanceAssignment Assign(string? technician, string? provider, Guid actor, DateTime atUtc, string scope, string priority, string reason)
    { if (Status is not (MaintenanceRequestStatus.UnderReview or MaintenanceRequestStatus.Assigned or MaintenanceRequestStatus.InProgress)) throw new InvalidOperationException("Request cannot be assigned in its current state."); if (_assignments.Count > 0) _assignments[^1].Cancel(); var assignment = MaintenanceAssignment.Create(technician, provider, actor, atUtc, scope, priority, reason); _assignments.Add(assignment); Status = MaintenanceRequestStatus.Assigned; return assignment; }
    public MaintenanceWorkLog ReportWork(Guid assignmentId, string description, decimal cost, DateTime atUtc)
    { if (Status is not (MaintenanceRequestStatus.Assigned or MaintenanceRequestStatus.InProgress)) throw new InvalidOperationException("Request has no active assignment."); var assignment = _assignments.SingleOrDefault(x => x.Id == assignmentId && x.Status == MaintenanceAssignmentStatus.Assigned) ?? throw new ArgumentException("Assignment is not active on this request.", nameof(assignmentId)); var log = MaintenanceWorkLog.Create(assignment.Id, description, cost, atUtc); _workLogs.Add(log); assignment.Complete(); Status = MaintenanceRequestStatus.AwaitingBranchConfirmation; return log; }
    public void ConfirmWork(Guid workLogId, bool operational, Guid employeeId, DateTime atUtc, Guid operationId)
    { if (Status != MaintenanceRequestStatus.AwaitingBranchConfirmation) throw new InvalidOperationException("Request is not awaiting branch confirmation."); var log = _workLogs.SingleOrDefault(x => x.Id == workLogId) ?? throw new ArgumentException("Work log does not belong to this request.", nameof(workLogId)); log.ConfirmBranch(operational, employeeId, atUtc, operationId); Status = operational ? MaintenanceRequestStatus.AwaitingCentralReview : MaintenanceRequestStatus.InProgress; }
    public void CloseAfterCentralReview() { EnsureStatus(MaintenanceRequestStatus.AwaitingCentralReview); Status = MaintenanceRequestStatus.Closed; }
    public void AddDocument(MaintenanceDocumentType type, string key, string name, string contentType, Guid actor, DateTime atUtc, ReadOnlySpan<byte> hash) { if (Status is MaintenanceRequestStatus.Closed or MaintenanceRequestStatus.Rejected) throw new InvalidOperationException("Final request cannot accept documents."); _documents.Add(MaintenanceDocument.Create(type, key, name, contentType, actor, atUtc, hash)); }
    public void RecordEvent(MaintenanceRequestEventType type, Guid actor, DateTime atUtc, string? notes = null) { if (_events.Count > 0 && atUtc < _events[^1].OccurredAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); _events.Add(MaintenanceRequestEvent.Create(type, actor, atUtc, notes)); }
    private void EnsureStatus(MaintenanceRequestStatus expected) { if (Status != expected) throw new InvalidOperationException("Invalid maintenance request state transition."); }
    private static void Required(string s, int max, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > max) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime at) { if (at.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(at)); }
}
