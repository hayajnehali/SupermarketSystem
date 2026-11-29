using Branch.Domain.Inventory.Quarantines;
using Branch.Domain.Inventory.Stock;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Disposals;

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

/// <summary>
/// يمثل كمية أُتلفت فعلياً من سجل عزل ودفعة محددين، ويحفظ تكلفة الدفعة وقت التنفيذ.
/// </summary>
public sealed class InventoryDisposalLine : EntityBase
{
    private InventoryDisposalLine()
    {
    }

    public Guid InventoryBatchId { get; private set; }
    public Guid InventoryQuarantineId { get; private set; }
    public decimal DisposedQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }

    internal static InventoryDisposalLine Create(
        InventoryDisposalRequest request,
        InventoryDisposalLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.RequestLine);
        ArgumentNullException.ThrowIfNull(input.Quarantine);
        ArgumentNullException.ThrowIfNull(input.Batch);

        if (request.Lines.All(line => line.Id != input.RequestLine.Id))
            throw new InvalidOperationException("The disposal line must belong to the approved request.");

        if (input.RequestLine.InventoryQuarantineId != input.Quarantine.Id
            || input.RequestLine.InventoryBatchId != input.Batch.Id
            || input.Quarantine.InventoryBatchId != input.Batch.Id)
            throw new InvalidOperationException("The request line, quarantine and actual batch must reference the same inventory records.");

        if (input.Quarantine.Status != InventoryQuarantineStatus.DisposalRequested)
            throw new InvalidOperationException("The quarantine must be reserved for an approved disposal request.");

        if (input.ApprovedQuantity < 0 || input.ApprovedQuantity > input.RequestLine.RequestedQuantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Approved quantity must be between zero and the requested quantity.");

        if (input.DisposedQuantity <= 0 || input.DisposedQuantity > input.ApprovedQuantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Disposed quantity must be positive and cannot exceed the approved quantity.");

        if (input.DisposedQuantity > input.Quarantine.Quantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Disposed quantity cannot exceed the original quarantined quantity.");

        return new InventoryDisposalLine
        {
            InventoryBatchId = input.Batch.Id,
            InventoryQuarantineId = input.Quarantine.Id,
            DisposedQuantity = input.DisposedQuantity,
            UnitCostSnapshot = input.Batch.UnitCost
        };
    }
}
