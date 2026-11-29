using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Quarantines;

/// <summary>
/// يمثل طلباً منشأً في الفرع لإتلاف كميات معزولة؛ يحتفظ بسبب الطلب وأسطر الكميات التي تنتظر قرار Central.
/// </summary>
public sealed class InventoryDisposalRequest : AggregateRoot
{
    private readonly List<InventoryDisposalRequestLine> _lines = [];

    private InventoryDisposalRequest()
    {
    }

    public Guid SourceBranchId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public InventoryDisposalRequestStatus Status { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public IReadOnlyCollection<InventoryDisposalRequestLine> Lines => _lines.AsReadOnly();

    /// <summary>
    /// ينشئ طلب إتلاف فرعياً من سطر واحد أو أكثر، ويرفض السطور الفارغة أو المكررة أو ذات الكميات غير الموجبة.
    /// </summary>
    public static InventoryDisposalRequest Create(
        Guid sourceBranchId,
        Guid requestedByEmployeeId,
        DateTime requestedAtUtc,
        string reason,
        IEnumerable<InventoryDisposalRequestLineInput> lines)
    {
        EnsureIdentity(sourceBranchId, nameof(sourceBranchId));
        EnsureIdentity(requestedByEmployeeId, nameof(requestedByEmployeeId));
        EnsureUtc(requestedAtUtc, nameof(requestedAtUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000)
            throw new ArgumentOutOfRangeException(nameof(reason));

        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.ToArray();
        if (inputs.Length == 0)
            throw new ArgumentException("A disposal request must contain at least one line.", nameof(lines));

        if (inputs.Select(x => x.InventoryQuarantineId).Distinct().Count() != inputs.Length)
            throw new InvalidOperationException("A quarantine can appear only once in a disposal request.");

        var request = new InventoryDisposalRequest
        {
            SourceBranchId = sourceBranchId,
            RequestedByEmployeeId = requestedByEmployeeId,
            RequestedAtUtc = requestedAtUtc,
            Reason = reason,
            Status = InventoryDisposalRequestStatus.Submitted
        };

        request._lines.AddRange(inputs.Select(InventoryDisposalRequestLine.Create));
        return request;
    }

    /// <summary>
    /// يسجل انتقال الطلب إلى المراجعة بعد مزامنته إلى Central.
    /// </summary>
    public void MarkUnderReview()
    {
        EnsureStatus(InventoryDisposalRequestStatus.Submitted);
        Status = InventoryDisposalRequestStatus.UnderReview;
    }

    /// <summary>
    /// يطبق قرار Central النهائي على الطلب دون إنشاء أثر الإتلاف الفعلي داخل هذا الكلاس.
    /// </summary>
    public void ApplyCentralDecision(bool approved)
    {
        if (Status is not (InventoryDisposalRequestStatus.Submitted or InventoryDisposalRequestStatus.UnderReview))
            throw new InvalidOperationException("Only a submitted or under-review request can receive a central decision.");

        Status = approved
            ? InventoryDisposalRequestStatus.Approved
            : InventoryDisposalRequestStatus.Rejected;
    }

    private void EnsureStatus(InventoryDisposalRequestStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Disposal request must be in {expected} status to perform this operation.");
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}

/// <summary>
/// يحمل بيانات سطر طلب الإتلاف قبل ضمه إلى الطلب الرئيسي.
/// </summary>
public sealed record InventoryDisposalRequestLineInput(
    Guid InventoryQuarantineId,
    Guid InventoryBatchId,
    decimal RequestedQuantity);

/// <summary>
/// يمثل كمية مطلوبة للإتلاف من سجل عزل ودفعة محددين، ولا يملك دورة حياة مستقلة عن طلب الإتلاف.
/// </summary>
public sealed class InventoryDisposalRequestLine : EntityBase
{
    private InventoryDisposalRequestLine()
    {
    }

    public Guid InventoryQuarantineId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal RequestedQuantity { get; private set; }

    internal static InventoryDisposalRequestLine Create(InventoryDisposalRequestLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.InventoryQuarantineId == Guid.Empty || input.InventoryBatchId == Guid.Empty)
            throw new ArgumentException("Quarantine and batch identifiers are required.", nameof(input));
        if (input.RequestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Requested disposal quantity must be positive.");

        return new InventoryDisposalRequestLine
        {
            InventoryQuarantineId = input.InventoryQuarantineId,
            InventoryBatchId = input.InventoryBatchId,
            RequestedQuantity = input.RequestedQuantity
        };
    }
}

/// <summary>
/// يحدد حالة طلب الإتلاف بين الإرسال والمراجعة والقرار المركزي النهائي.
/// </summary>
public enum InventoryDisposalRequestStatus : byte
{
    Submitted = 1,
    UnderReview = 2,
    Approved = 3,
    Rejected = 4
}
