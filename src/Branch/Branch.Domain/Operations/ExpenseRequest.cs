using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Operations;

/// <summary>
/// مراحل تنفيذ طلب المصروف من الفرع إلى مراجعة Central.
/// </summary>
public enum ExpenseRequestStatus : byte { Submitted = 1, UnderReview = 2, ReturnedForCorrection = 3, Approved = 4, Rejected = 5, Executed = 6, Reviewed = 7 }
/// <summary>
/// مراحل المستندات المؤيدة لطلب المصروف أو تنفيذه.
/// </summary>
public enum ExpenseDocumentStage : byte { Quotation = 1, ProForma = 2, FinalInvoice = 3, PaymentProof = 4, OtherApproved = 5 }
/// <summary>
/// حالات إرسال وتنفيذ المصروف بعد موافقة Central.
/// </summary>
public enum ExpenseExecutionStatus : byte { SubmittedForReview = 1, Reviewed = 2, ReturnedForCorrection = 3 }

/// <summary>
/// بيانات وصفية لملف مؤيد محفوظ خارج قاعدة البيانات.
/// </summary>
public sealed class ExpenseRequestDocument : EntityBase
{
    private ExpenseRequestDocument() { }
    public ExpenseDocumentStage Stage { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public Guid UploadedByEmployeeId { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }
    public byte[] DocumentHash { get; private set; } = [];
    public long SizeBytes { get; private set; }
    internal static ExpenseRequestDocument Create(ExpenseDocumentStage stage, string key, string name, string type, Guid actor, DateTime atUtc, ReadOnlySpan<byte> hash, long size)
    { if (!Enum.IsDefined(stage)) throw new ArgumentOutOfRangeException(nameof(stage)); Required(key, 500, nameof(key)); Required(name, 255, nameof(name)); Required(type, 100, nameof(type)); if (actor == Guid.Empty) throw new ArgumentException("Employee identity is required.", nameof(actor)); if (hash.Length != 32) throw new ArgumentException("Document hash must be SHA-256.", nameof(hash)); if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); return new() { Stage = stage, StorageKey = key, OriginalFileName = name, ContentType = type, UploadedByEmployeeId = actor, UploadedAtUtc = atUtc, DocumentHash = hash.ToArray(), SizeBytes = size }; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
}

/// <summary>
/// جذر طلب مصروف فرعي قابل للمراجعة على نسخ متعاقبة من التقدير.
/// </summary>
public sealed class ExpenseRequest : AggregateRoot
{
    private readonly List<ExpenseRequestDocument> _documents = [];
    private ExpenseRequest() { }
    public Guid SourceBranchId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public int RevisionNumber { get; private set; }
    public Guid OperationId { get; private set; }
    public Guid ExpenseCategoryId { get; private set; }
    public decimal EstimatedAmount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public ExpenseRequestStatus Status { get; private set; }
    public IReadOnlyCollection<ExpenseRequestDocument> Documents => _documents.AsReadOnly();
    public static ExpenseRequest Submit(Guid branchId, string number, int revision, Guid operationId, Guid categoryId, decimal amount, string reason, Guid employeeId, DateTime atUtc)
    { if (branchId == Guid.Empty || operationId == Guid.Empty || categoryId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Request identities are required."); Required(number, 50, nameof(number)); if (revision <= 0 || amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount)); Required(reason, 1000, nameof(reason)); Utc(atUtc); return new() { SourceBranchId = branchId, RequestNumber = number, RevisionNumber = revision, OperationId = operationId, ExpenseCategoryId = categoryId, EstimatedAmount = amount, Reason = reason.Trim(), RequestedByEmployeeId = employeeId, RequestedAtUtc = atUtc, Status = ExpenseRequestStatus.Submitted }; }
    public ExpenseRequestDocument AddDocument(ExpenseDocumentStage stage, string key, string filename, string contentType, Guid employeeId, DateTime atUtc, ReadOnlySpan<byte> hash, long size) { if (Status is ExpenseRequestStatus.Rejected or ExpenseRequestStatus.Reviewed) throw new InvalidOperationException("Final expense request cannot accept documents."); var document = ExpenseRequestDocument.Create(stage, key, filename, contentType, employeeId, atUtc, hash, size); _documents.Add(document); return document; }
    public void Revise(int nextRevision, Guid operationId, decimal estimate, string reason, DateTime atUtc) { if (Status != ExpenseRequestStatus.ReturnedForCorrection) throw new InvalidOperationException("Only a returned request can be revised."); if (nextRevision != RevisionNumber + 1 || operationId == Guid.Empty || estimate <= 0) throw new ArgumentException("Revision sequence, operation and estimate must be valid."); Required(reason, 1000, nameof(reason)); Utc(atUtc); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); RevisionNumber = nextRevision; OperationId = operationId; EstimatedAmount = estimate; Reason = reason.Trim(); RequestedAtUtc = atUtc; Status = ExpenseRequestStatus.Submitted; }
    public void ApplyCentralDecision(bool approved) { if (Status != ExpenseRequestStatus.Submitted) throw new InvalidOperationException("Only a submitted request can receive Central decision."); Status = approved ? ExpenseRequestStatus.Approved : ExpenseRequestStatus.Rejected; }
    public ExpenseExecution Execute(Guid approvalId, decimal approvedAmount, decimal actualAmount, string currency, Guid employeeId, DateTime atUtc, Guid operationId)
    { if (Status != ExpenseRequestStatus.Approved) throw new InvalidOperationException("Expense requires Central approval before execution."); if (approvalId == Guid.Empty || operationId == Guid.Empty || employeeId == Guid.Empty) throw new ArgumentException("Approval, operation and employee identities are required."); if (approvedAmount != EstimatedAmount || actualAmount != approvedAmount) throw new InvalidOperationException("Actual expense must equal the exact approved request revision amount."); if (currency != "JOD") throw new ArgumentException("First-release expenses use JOD.", nameof(currency)); Utc(atUtc); if (atUtc < RequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); var result = ExpenseExecution.Create(Id, SourceBranchId, approvalId, operationId, actualAmount, employeeId, atUtc); Status = ExpenseRequestStatus.Executed; return result; }
    private static void Required(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// سجل تنفيذ مصروف فعلي واحد مرتبط بقرار الموافقة والعملية الفرعية.
/// </summary>
public sealed class ExpenseExecution : AggregateRoot
{
    private ExpenseExecution() { }
    public Guid ExpenseRequestId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    public Guid ApprovedExpenseApprovalId { get; private set; }
    public Guid OperationId { get; private set; }
    public decimal ActualAmount { get; private set; }
    public Guid ExecutedByEmployeeId { get; private set; }
    public DateTime ExecutedAtUtc { get; private set; }
    public ExpenseExecutionStatus Status { get; private set; }
    internal static ExpenseExecution Create(Guid requestId, Guid branchId, Guid approvalId, Guid operationId, decimal amount, Guid employeeId, DateTime atUtc) => new() { ExpenseRequestId = requestId, SourceBranchId = branchId, ApprovedExpenseApprovalId = approvalId, OperationId = operationId, ActualAmount = amount, ExecutedByEmployeeId = employeeId, ExecutedAtUtc = atUtc, Status = ExpenseExecutionStatus.SubmittedForReview };
    public void Review(bool accepted) { if (Status != ExpenseExecutionStatus.SubmittedForReview) throw new InvalidOperationException("Execution is already reviewed."); Status = accepted ? ExpenseExecutionStatus.Reviewed : ExpenseExecutionStatus.ReturnedForCorrection; }
}
