using Supermarket.Domain.Shared.Entities;
namespace Branch.Domain.ProductCatalog.ProductRequests;

public enum ProductRequestStatus : byte { Submitted = 1, UnderReview = 2, Approved = 3, Rejected = 4, ReturnedForCorrection = 5 }

/// <summary>
/// بند اقتراح منتج مصدره Branch؛ يحفظ البيانات الثنائية اللغة كما أدخلها الفرع قبل مراجعة Central.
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
        EnsureCompletePair(descriptionAr, descriptionEn, 2000, nameof(descriptionAr)); EnsureCompletePair(brandAr, brandEn, 150, nameof(brandAr));
        EnsureCompletePair(unitAr, unitEn, 300, nameof(unitAr)); EnsureMaxLength(sku, 60, nameof(sku)); EnsureMaxLength(countryCode, 2, nameof(countryCode));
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
/// جذر طلب المنتج في Branch؛ يملك صياغة الاقتراح وإرساله، بينما تظل مراجعة المنتج وإنشاؤه في Central.
/// </summary>
public sealed class ProductRequest : AggregateRoot
{
    private readonly List<ProductRequestLine> _lines = [];
    private ProductRequest() { }
    public Guid SourceBranchId { get; private set; }
    public Guid RequestedByEmployeeId { get; private set; }
    public string? RequestReason { get; private set; }
    public DateTime? SubmittedAtUtc { get; private set; }
    public ProductRequestStatus? Status { get; private set; }
    public IReadOnlyCollection<ProductRequestLine> Lines => _lines.AsReadOnly();

    public static ProductRequest CreateDraft(Guid sourceBranchId, Guid requestedByEmployeeId, DateTime createdAtUtc, string? reason = null)
    {
        if (sourceBranchId == Guid.Empty || requestedByEmployeeId == Guid.Empty) throw new ArgumentException("Branch and employee identities are required.");
        if (createdAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(createdAtUtc));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new ProductRequest { SourceBranchId = sourceBranchId, RequestedByEmployeeId = requestedByEmployeeId,
            CreatedAtUtc = createdAtUtc, RequestReason = reason };
    }
    public void AddLine(string? sku, string nameAr, string nameEn, string? descriptionAr = null, string? descriptionEn = null,
        Guid? categoryId = null, string? brandAr = null, string? brandEn = null, string? countryCode = null,
        string? unitAr = null, string? unitEn = null, string? additionalInfo = null)
    {
        EnsureDraft();
        _lines.Add(ProductRequestLine.Create(sku, nameAr, nameEn, descriptionAr, descriptionEn, categoryId, brandAr, brandEn,
            countryCode, unitAr, unitEn, additionalInfo));
    }
    public void Submit(DateTime submittedAtUtc)
    {
        EnsureDraft(); if (_lines.Count == 0) throw new InvalidOperationException("A product request requires at least one proposal line.");
        if (submittedAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(submittedAtUtc));
        if (submittedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(submittedAtUtc));
        SubmittedAtUtc = submittedAtUtc; Status = ProductRequestStatus.Submitted;
    }
    public void ApplyCentralStatus(ProductRequestStatus status)
    {
        if (Status is not (ProductRequestStatus.Submitted or ProductRequestStatus.UnderReview))
            throw new InvalidOperationException("Only an open submitted product request can receive Central status updates.");
        if (status is not (ProductRequestStatus.UnderReview or ProductRequestStatus.Approved or ProductRequestStatus.Rejected or ProductRequestStatus.ReturnedForCorrection))
            throw new ArgumentOutOfRangeException(nameof(status));
        Status = status;
    }
    private void EnsureDraft() { if (Status.HasValue) throw new InvalidOperationException("A submitted product request cannot be structurally changed."); }
}
