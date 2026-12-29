using Branch.Domain.Inventory.InventoryDisposalRequests;
using Branch.Domain.Inventory.InventoryQuarantines;
using Branch.Domain.Inventory.InventoryBatches;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryDisposals;

/// <summary>
/// يمثل واقعة إتلاف مادي نُفذت في الفرع بعد موافقة Central؛ يثبت مرجع الموافقة والمنفذ والتوقيت والكميات والتكلفة الفعلية.
/// </summary>
public sealed class InventoryDisposal : AggregateRoot
{
    private readonly List<InventoryDisposalLine> _lines = [];

    private InventoryDisposal()
    {
    }

    public Guid InventoryDisposalRequestId { get; private set; }
    public Guid ApprovalDecisionId { get; private set; }
    public Guid ExecutedByEmployeeId { get; private set; }
    public DateTime ExecutedAtUtc { get; private set; }
    public string? EvidenceReference { get; private set; }
    public IReadOnlyCollection<InventoryDisposalLine> Lines => _lines.AsReadOnly();

    /// <summary>
    /// ينشئ سجل تنفيذ إتلاف من طلب معتمد، ويتحقق من ارتباط كل سطر بطلبه وعزله ودفعتِه ومن عدم تجاوز الكمية المعتمدة.
    /// يجب على Application التحقق من المتبقي الفعلي ومصدر أمر الموافقة داخل معاملة الفرع نفسها.
    /// </summary>
    public static InventoryDisposal Create(
        InventoryDisposalRequest request,
        Guid approvalDecisionId,
        Guid executedByEmployeeId,
        DateTime executedAtUtc,
        IEnumerable<InventoryDisposalLineInput> lines,
        string? evidenceReference = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Status != InventoryDisposalRequestStatus.Approved)
            throw new InvalidOperationException("Only an approved disposal request can be physically executed.");

        EnsureIdentity(approvalDecisionId, nameof(approvalDecisionId));
        EnsureIdentity(executedByEmployeeId, nameof(executedByEmployeeId));
        EnsureUtc(executedAtUtc, nameof(executedAtUtc));
        if (evidenceReference is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(evidenceReference));

        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.ToArray();
        if (inputs.Length == 0)
            throw new ArgumentException("A disposal execution must contain at least one line.", nameof(lines));

        if (inputs.Select(x => x?.Quarantine?.Id).Distinct().Count() != inputs.Length)
            throw new InvalidOperationException("A quarantine can appear only once in a disposal execution.");

        var disposal = new InventoryDisposal
        {
            InventoryDisposalRequestId = request.Id,
            ApprovalDecisionId = approvalDecisionId,
            ExecutedByEmployeeId = executedByEmployeeId,
            ExecutedAtUtc = executedAtUtc,
            EvidenceReference = evidenceReference
        };

        disposal._lines.AddRange(inputs.Select(input => InventoryDisposalLine.Create(request, input)));
        return disposal;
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
/// يحمل بيانات تنفيذ سطر إتلاف قبل ربطه بالطلب المعتمد وسجل العزل والدفعة الفعلية.
/// </summary>
public sealed record InventoryDisposalLineInput(
    InventoryDisposalRequestLine RequestLine,
    InventoryQuarantine Quarantine,
    InventoryBatch Batch,
    decimal ApprovedQuantity,
    decimal DisposedQuantity);

