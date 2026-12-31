using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.ProductCatalog.ProductRequests;

public enum ProductRequestStatus : byte { Submitted = 1, UnderReview = 2, Approved = 3, Rejected = 4, ReturnedForCorrection = 5 }
public enum ProductRequestDecisionType : byte { Approve = 1, Reject = 2, ReturnForCorrection = 3 }

/// <summary>
/// بند مقترح ضمن طلب منتج؛ يحفظ الاقتراح كما أدخله الفرع دون إنشاء Product فعلي قبل موافقة Central.
/// </summary>
public sealed class ProductRequestLine : EntityBase
{
    private ProductRequestLine() { }
    public string? ProposedSku { get; private set; }
    public string ProposedNameAr { get; private set; } = string.Empty;
    public string ProposedNameEn { get; private set; } = string.Empty;
    public string? ProposedDescriptionAr { get; private set; }
    public string? ProposedDescriptionEn { get; private set; }
    public Guid? ProposedCategoryId { get; private set; }
    public string? ProposedBrandNameAr { get; private set; }
    public string? ProposedBrandNameEn { get; private set; }
    public string? ProposedCountryCode { get; private set; }
    public string? ProposedUnitDescriptionAr { get; private set; }
    public string? ProposedUnitDescriptionEn { get; private set; }
    public string? ProposedAdditionalInfo { get; private set; }

    internal static ProductRequestLine Create(string? sku, string nameAr, string nameEn, string? descriptionAr, string? descriptionEn,
        Guid? categoryId, string? brandAr, string? brandEn, string? countryCode, string? unitAr, string? unitEn, string? additionalInfo)
    {
        EnsureRequiredText(nameAr, 200, nameof(nameAr)); EnsureRequiredText(nameEn, 200, nameof(nameEn));
        EnsureCompletePair(descriptionAr, descriptionEn, 2000, nameof(descriptionAr));
        EnsureCompletePair(brandAr, brandEn, 150, nameof(brandAr)); EnsureCompletePair(unitAr, unitEn, 300, nameof(unitAr));
        EnsureMaxLength(sku, 60, nameof(sku)); EnsureMaxLength(countryCode, 2, nameof(countryCode));
        if (categoryId == Guid.Empty) throw new ArgumentException("Category identity cannot be empty when supplied.", nameof(categoryId));
        if (countryCode is not null && countryCode.Length != 2) throw new ArgumentException("Country code must contain two characters.", nameof(countryCode));
        if (additionalInfo is not null && System.Text.Encoding.Unicode.GetByteCount(additionalInfo) > 16384)
            throw new ArgumentOutOfRangeException(nameof(additionalInfo), "Proposal JSON cannot exceed 16 KiB.");
        return new ProductRequestLine { ProposedSku = sku, ProposedNameAr = nameAr, ProposedNameEn = nameEn,
            ProposedDescriptionAr = descriptionAr, ProposedDescriptionEn = descriptionEn, ProposedCategoryId = categoryId,
            ProposedBrandNameAr = brandAr, ProposedBrandNameEn = brandEn, ProposedCountryCode = countryCode,
            ProposedUnitDescriptionAr = unitAr, ProposedUnitDescriptionEn = unitEn, ProposedAdditionalInfo = additionalInfo };
    }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureMaxLength(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureCompletePair(string? first, string? second, int max, string name)
    {
        if ((first is null) != (second is null)) throw new ArgumentException("Localized values must be supplied as a complete pair.", name);
        EnsureMaxLength(first, max, name); EnsureMaxLength(second, max, name);
        if (first is not null && (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(second)))
            throw new ArgumentException("Optional localized values cannot be whitespace-only.", name);
    }
}

/// <summary>
/// قرار مركزي append-only تابع لطلب المنتج؛ يحتفظ بسبب القرار والفاعل والوقت.
/// </summary>
public sealed class ProductRequestDecision : EntityBase
{
    private ProductRequestDecision() { }
    public ProductRequestDecisionType Decision { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid DecidedByUserId { get; private set; }
    public DateTime DecidedAtUtc { get; private set; }
    internal static ProductRequestDecision Create(ProductRequestDecisionType decision, string reason, Guid actorId, DateTime atUtc)
    {
        if (!Enum.IsDefined(decision)) throw new ArgumentOutOfRangeException(nameof(decision));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        if (actorId == Guid.Empty) throw new ArgumentException("Actor identity cannot be empty.", nameof(actorId));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new ProductRequestDecision { Decision = decision, Reason = reason, DecidedByUserId = actorId, DecidedAtUtc = atUtc };
    }
}

/// <summary>
/// جذر طلب المنتج في Central؛ يستقبل طلب الفرع ويحتفظ بسجل قرارات غير قابل للاستبدال.
/// </summary>
public sealed class ProductRequest : AggregateRoot
{
    private readonly List<ProductRequestLine> _lines = [];
    private readonly List<ProductRequestDecision> _decisions = [];
    private ProductRequest() { }
    public Guid SourceBranchId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public DateTime SubmittedAtUtc { get; private set; }
    public DateTime? ReceivedAtCentralUtc { get; private set; }
    public string? RequestReason { get; private set; }
    public ProductRequestStatus Status { get; private set; } = ProductRequestStatus.Submitted;
    public IReadOnlyCollection<ProductRequestLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<ProductRequestDecision> Decisions => _decisions.AsReadOnly();

    public static ProductRequest Receive(Guid sourceBranchId, Guid employeeId, DateTime submittedAtUtc, string? reason = null)
    {
        EnsureIdentity(sourceBranchId, nameof(sourceBranchId)); EnsureIdentity(employeeId, nameof(employeeId)); EnsureUtc(submittedAtUtc, nameof(submittedAtUtc));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new ProductRequest { SourceBranchId = sourceBranchId, RequestedByEmployeeId = employeeId, SubmittedAtUtc = submittedAtUtc, RequestReason = reason };
    }
    public void AddReceivedLine(string? sku, string nameAr, string nameEn, string? descriptionAr = null, string? descriptionEn = null,
        Guid? categoryId = null, string? brandAr = null, string? brandEn = null, string? countryCode = null,
        string? unitAr = null, string? unitEn = null, string? additionalInfo = null)
    {
        EnsureAwaitingReview();
        _lines.Add(ProductRequestLine.Create(sku, nameAr, nameEn, descriptionAr, descriptionEn, categoryId, brandAr, brandEn,
            countryCode, unitAr, unitEn, additionalInfo));
    }
    public void MarkReceivedAtCentral(DateTime receivedAtUtc)
    {
        EnsureAwaitingReview(); EnsureUtc(receivedAtUtc, nameof(receivedAtUtc));
        if (receivedAtUtc < SubmittedAtUtc) throw new ArgumentOutOfRangeException(nameof(receivedAtUtc));
        if (_lines.Count == 0) throw new InvalidOperationException("A product request must contain at least one line before Central receipt is completed.");
        ReceivedAtCentralUtc = receivedAtUtc;
    }
    public void Decide(ProductRequestDecisionType decision, string reason, Guid actorId, DateTime decidedAtUtc)
    {
        EnsureAwaitingReview();
        if (_lines.Count == 0) throw new InvalidOperationException("A product request must contain at least one line before decision.");
        if (ReceivedAtCentralUtc is null) throw new InvalidOperationException("The request must be recorded as received by Central before decision.");
        var record = ProductRequestDecision.Create(decision, reason, actorId, decidedAtUtc);
        if (_decisions.Count > 0 && record.DecidedAtUtc < _decisions[^1].DecidedAtUtc)
            throw new ArgumentException("Decision timestamps must be chronological.", nameof(decidedAtUtc));
        _decisions.Add(record);
        Status = decision switch
        {
            ProductRequestDecisionType.Approve => ProductRequestStatus.Approved,
            ProductRequestDecisionType.Reject => ProductRequestStatus.Rejected,
            _ => ProductRequestStatus.ReturnedForCorrection
        };
    }
    private void EnsureAwaitingReview()
    {
        if (Status is not (ProductRequestStatus.Submitted or ProductRequestStatus.UnderReview or ProductRequestStatus.ReturnedForCorrection))
            throw new InvalidOperationException("The product request is not open for review.");
    }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
