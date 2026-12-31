using Central.Domain.Procurement.Enums;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using System.Text;
using System.Text.Json;
namespace Central.Domain.Procurement.Suppliers;

public enum SupplierStatus : byte { Pending = 1, Approved = 2, Suspended = 3 }

/// <summary>
/// جهة اتصال مملوكة للمورد؛ يحدد Supplier أيها الأساسية عبر PrimaryContactId.
/// </summary>
public sealed class SupplierContact : EntityBase
{
    private SupplierContact() { }
    public Guid SupplierId { get; private set; }
    public string ContactName { get; private set; } = string.Empty;
    public string? Position { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsActive { get; private set; } = true;
    internal static SupplierContact Create(Guid supplierId, string name, string? position, string? phone, string? email)
    {
        ProcurementInput.EnsureRequiredText(name, 150, nameof(name)); ProcurementInput.EnsureMaxLength(position, 100, nameof(position));
        ProcurementInput.EnsureMaxLength(phone, 32, nameof(phone)); ProcurementInput.EnsureMaxLength(email, 254, nameof(email));
        return new SupplierContact { SupplierId = supplierId, ContactName = name, Position = position, Phone = phone, Email = email };
    }
    internal void Deactivate()
    {
        if (!IsActive) throw new RuleViolationException("Supplier.ContactAlreadyInactive", "Contact is already inactive.");
        IsActive = false;
    }
}

/// <summary>
/// شروط تعاقدية مؤرخة بين المورد والمنتج.
/// </summary>
public sealed class SupplierProductTerms : EntityBase
{
    private SupplierProductTerms() { }
    public Guid SupplierId { get; private set; }
    public Guid ProductId { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public string? TermsPayload { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static SupplierProductTerms Create(Guid supplierId, Guid productId, DateTime fromUtc, DateTime? toUtc, string? termsPayload)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product identity cannot be empty.", nameof(productId));
        EnsureUtc(fromUtc, nameof(fromUtc)); ValidatePeriod(fromUtc, toUtc); ValidatePayload(termsPayload);
        return new() { SupplierId = supplierId, ProductId = productId, EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc, TermsPayload = termsPayload };
    }
    internal bool Overlaps(SupplierProductTerms other) => ProductId == other.ProductId &&
        EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) && other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);
    internal void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Supplier product terms are already inactive.");
        IsActive = false;
    }
    private static void ValidatePayload(string? payload)
    {
        if (payload is null) return;
        if (Encoding.Unicode.GetByteCount(payload) > 32768) throw new ArgumentOutOfRangeException(nameof(payload));
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || version.GetInt32() != 1 ||
            !root.TryGetProperty("terms", out var terms) || terms.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Terms payload must be a version-1 object containing a terms object.", nameof(payload));
    }
    private static void ValidatePeriod(DateTime fromUtc, DateTime? toUtc)
    {
        if (toUtc.HasValue) { EnsureUtc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}


/// <summary>
/// سعر مؤرخ يقدمه المورد لمنتج؛ الإنهاء يحدد وقت انتهاء سريانه، والتعطيل يلغي سعراً أُدخل بالخطأ.
/// </summary>
public sealed class SupplierProductPrice : EntityBase
{
    /// <summary>The highest price that can be stored.</summary>
    public const decimal MaxPrice = ProcurementInput.MaxAmount;

    private SupplierProductPrice() { }
    public Guid SupplierId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public decimal UnitPurchasePrice { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static SupplierProductPrice Create(Guid supplierId, Guid productId, Guid unitId, decimal price, DateTime fromUtc, DateTime? toUtc)
    {
        ProcurementInput.EnsureIdentity(productId, nameof(productId)); ProcurementInput.EnsureIdentity(unitId, nameof(unitId));
        ProcurementInput.EnsureValidAmount(price, nameof(price));
        ProcurementInput.EnsureValidPeriod(fromUtc, toUtc);
        return new() { SupplierId = supplierId, ProductId = productId, ProductUnitId = unitId, UnitPurchasePrice = price,
            EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }
    internal bool IsForSameUnit(SupplierProductPrice other) => ProductId == other.ProductId && ProductUnitId == other.ProductUnitId;
    internal bool Overlaps(SupplierProductPrice other) => IsForSameUnit(other) &&
        EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) && other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);
    /// <summary>The price stays active, because it still applies until its end and still blocks an overlapping one.</summary>
    internal void EndAt(DateTime atUtc)
    {
        EnsureActive();
        if (EffectiveToUtc.HasValue) throw new RuleViolationException("Supplier.PriceAlreadyEnded", "Supplier product price already has an end.");
        ProcurementInput.EnsureValidPeriod(EffectiveFromUtc, atUtc);
        EffectiveToUtc = atUtc;
    }
    internal void Deactivate()
    {
        EnsureActive();
        IsActive = false;
    }
    private void EnsureActive() { if (!IsActive) throw new RuleViolationException("Supplier.PriceAlreadyInactive", "Supplier product price is already inactive."); }
}

/// <summary>
/// معرف منتج لدى المورد محفوظ بصيغته الأصلية.
/// </summary>
public sealed class SupplierProductIdentifier : EntityBase
{
    private SupplierProductIdentifier() { }
    public Guid SupplierId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? ProductUnitId { get; private set; }
    public string? SupplierProductCode { get; private set; }
    public string? SupplierBarcode { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static SupplierProductIdentifier Create(Guid supplierId, Guid productId, Guid? unitId, string? supplierCode, string? barcode)
    {
        ProcurementInput.EnsureIdentity(productId, nameof(productId));
        if (unitId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Product unit identity cannot be empty when provided.", nameof(unitId));
        if (supplierCode is null && barcode is null)
            throw new InvalidInputException("Supplier.IdentifierRequired", "At least one supplier product code or barcode is required.");
        EnsureValidIdentifier(supplierCode, 80, nameof(supplierCode)); EnsureValidIdentifier(barcode, 64, nameof(barcode));
        return new() { SupplierId = supplierId, ProductId = productId, ProductUnitId = unitId, SupplierProductCode = supplierCode, SupplierBarcode = barcode };
    }
    internal void Deactivate()
    {
        if (!IsActive) throw new RuleViolationException("Supplier.IdentifierAlreadyInactive", "Supplier product identifier is already inactive.");
        IsActive = false;
    }
    // The value is kept exactly as the supplier writes it, so a blank one is rejected instead of being dropped.
    private static void EnsureValidIdentifier(string? value, int max, string name) { if (value is not null) ProcurementInput.EnsureRequiredText(value, max, name); }
}

/// <summary>
/// نسخة مؤرخة من شروط الإرجاع الخاصة بالمورد.
/// </summary>
public sealed class SupplierReturnTerms : EntityBase
{
    private const int ReasonsSchemaVersion = 1;

    private SupplierReturnTerms() { }
    public Guid SupplierId { get; private set; }
    public int Version { get; private set; }
    /// <summary>The stored form of the accepted reasons; read it through <see cref="ReadReasons"/>.</summary>
    public string? AcceptedReasons { get; private set; }
    public int? ReturnWindowDays { get; private set; }
    public string? GoodsConditionRequirements { get; private set; }
    public string? PackagingRequirements { get; private set; }
    public string? ExpiryRequirements { get; private set; }
    public SupplierReturnTransportCostResponsibility? TransportCostResponsibility { get; private set; }
    public SupplierReturnCompensationMethod? CompensationMethod { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public Guid RecordedByUserId { get; private set; }

    internal static SupplierReturnTerms Create(Guid supplierId, int version, IReadOnlyCollection<SupplierReturnReason>? acceptedReasons,
        int? returnWindowDays, string? goodsRequirements, string? packagingRequirements, string? expiryRequirements,
        SupplierReturnTransportCostResponsibility? transport, SupplierReturnCompensationMethod? compensation,
        DateTime fromUtc, DateTime recordedAtUtc, Guid actorId)
    {
        if (returnWindowDays < 0) throw new InvalidInputException(ValidationMessageKeys.AtLeast, "The return window cannot be negative.", nameof(returnWindowDays), 0);
        ProcurementInput.EnsureMaxLength(goodsRequirements, 1000, nameof(goodsRequirements));
        ProcurementInput.EnsureMaxLength(packagingRequirements, 1000, nameof(packagingRequirements));
        ProcurementInput.EnsureMaxLength(expiryRequirements, 1000, nameof(expiryRequirements));
        if (transport.HasValue && !Enum.IsDefined(transport.Value)) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Unknown transport cost responsibility.", nameof(transport));
        if (compensation.HasValue && !Enum.IsDefined(compensation.Value)) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Unknown compensation method.", nameof(compensation));
        ProcurementInput.EnsureUtc(fromUtc, nameof(fromUtc)); ProcurementInput.EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));
        ProcurementInput.EnsureIdentity(actorId, nameof(actorId));
        return new() { SupplierId = supplierId, Version = version, AcceptedReasons = WriteReasons(acceptedReasons), ReturnWindowDays = returnWindowDays,
            GoodsConditionRequirements = goodsRequirements, PackagingRequirements = packagingRequirements,
            ExpiryRequirements = expiryRequirements, TransportCostResponsibility = transport,
            CompensationMethod = compensation, EffectiveFromUtc = fromUtc,
            RecordedAtUtc = recordedAtUtc, RecordedByUserId = actorId };
    }

    /// <summary>The accepted reasons, or an empty list when none were recorded.</summary>
    public static IReadOnlyList<SupplierReturnReason> ReadReasons(string? acceptedReasons)
    {
        if (acceptedReasons is null) return [];
        using var document = JsonDocument.Parse(acceptedReasons);
        return [.. document.RootElement.GetProperty("acceptedReasonCodes").EnumerateArray().Select(x => (SupplierReturnReason)x.GetByte())];
    }

    internal void EndAt(DateTime atUtc) => EffectiveToUtc = atUtc;

    private static string? WriteReasons(IReadOnlyCollection<SupplierReturnReason>? reasons)
    {
        if (reasons is null or { Count: 0 }) return null;
        if (reasons.Any(x => !Enum.IsDefined(x)) || reasons.Distinct().Count() != reasons.Count)
            throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Accepted reasons must be known and unique.", nameof(reasons));
        return JsonSerializer.Serialize(new { schemaVersion = ReasonsSchemaVersion, acceptedReasonCodes = reasons.Select(x => (int)x) });
    }
}

/// <summary>
/// مسؤولية تكاليف النقل الواردة في شروط إرجاع المورد.
/// </summary>
public enum SupplierReturnTransportCostResponsibility : byte { Supplier = 1, Supermarket = 2, AgreedPerCase = 3 }

/// <summary>
/// جذر تجميع المورد المركزي؛ يدير الاعتماد والإيقاف وجهات الاتصال ويحفظ السجل التاريخي.
/// المورد الموقوف لا يُعدّل منه إلا شروط الإرجاع، لأن بضاعته السابقة قد تُرجع إليه (TD-59).
/// </summary>
public sealed class Supplier : AggregateRoot
{
    private readonly List<SupplierContact> _contacts = [];
    private readonly List<SupplierProductTerms> _productTerms = [];
    private readonly List<SupplierProductPrice> _productPrices = [];
    private readonly List<SupplierProductIdentifier> _productIdentifiers = [];
    private readonly List<SupplierReturnTerms> _returnTerms = [];
    private Supplier() { }
    public string SupplierCode { get; private set; } = string.Empty;
    public string LegalName { get; private set; } = string.Empty;
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public string? Address { get; private set; }
    public SupplierStatus Status { get; private set; } = SupplierStatus.Pending;
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? SuspendedAtUtc { get; private set; }
    public Guid? SuspendedByUserId { get; private set; }
    public string? SuspensionReason { get; private set; }
    /// <summary>
    /// جهة الاتصال الأساسية النشطة، أو فارغ إذا لم تُحدد؛ معرّف واحد يضمن ألا تكون أكثر من جهة أساسية.
    /// </summary>
    public Guid? PrimaryContactId { get; private set; }
    public IReadOnlyCollection<SupplierContact> Contacts => _contacts.AsReadOnly();
    public IReadOnlyCollection<SupplierProductTerms> ProductTerms => _productTerms.AsReadOnly();
    public IReadOnlyCollection<SupplierProductPrice> ProductPrices => _productPrices.AsReadOnly();
    public IReadOnlyCollection<SupplierProductIdentifier> ProductIdentifiers => _productIdentifiers.AsReadOnly();
    public IReadOnlyCollection<SupplierReturnTerms> ReturnTerms => _returnTerms.AsReadOnly();

    public static Supplier Create(string supplierCode, string legalName, string? email = null, string? phone = null, string? address = null)
    {
        ProcurementInput.EnsureRequiredText(supplierCode, 40, nameof(supplierCode));
        if (supplierCode != supplierCode.Trim())
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Supplier code cannot contain leading or trailing whitespace.", nameof(supplierCode));
        EnsureValidDetails(legalName, email, phone, address);
        return new Supplier { SupplierCode = supplierCode, LegalName = legalName, ContactEmail = email, ContactPhone = phone, Address = address };
    }
    public void UpdateDetails(string legalName, string? email, string? phone, string? address)
    {
        EnsureNotSuspended(); EnsureValidDetails(legalName, email, phone, address);
        LegalName = legalName; ContactEmail = email; ContactPhone = phone; Address = address;
    }
    public void AddContact(string name, string? position, string? phone, string? email, bool primary)
    {
        EnsureNotSuspended();
        if (primary && PrimaryContactId.HasValue) throw new RuleViolationException("Supplier.PrimaryContactExists", "Only one active primary contact is allowed.");
        var contact = SupplierContact.Create(Id, name, position, phone, email);
        _contacts.Add(contact);
        if (primary) PrimaryContactId = contact.Id;
    }
    public void SetPrimaryContact(Guid contactId)
    {
        EnsureNotSuspended();
        var target = RequireChild(_contacts, contactId, "Supplier.ContactNotFound");
        if (!target.IsActive) throw new RuleViolationException("Supplier.ContactInactive", "An inactive contact cannot be primary.");
        PrimaryContactId = target.Id;
    }
    public void DeactivateContact(Guid contactId)
    {
        EnsureNotSuspended();
        RequireChild(_contacts, contactId, "Supplier.ContactNotFound").Deactivate();
        if (PrimaryContactId == contactId) PrimaryContactId = null;
    }
    public void AddProductTerms(Guid productId, DateTime effectiveFromUtc, DateTime? effectiveToUtc = null, string? termsPayload = null)
    {
        EnsureNotSuspended();
        var terms = SupplierProductTerms.Create(Id, productId, effectiveFromUtc, effectiveToUtc, termsPayload);
        if (_productTerms.Any(x => x.IsActive && x.Overlaps(terms))) throw new InvalidOperationException("Active supplier/product terms periods cannot overlap.");
        _productTerms.Add(terms);
    }
    public void DeactivateProductTerms(Guid termsId)
    {
        EnsureNotSuspended();
        RequireChild(_productTerms, termsId, "Supplier.ProductTermsNotFound").Deactivate();
    }
    public void AddProductPrice(Guid productId, Guid productUnitId, decimal unitPurchasePrice, DateTime effectiveFromUtc, DateTime? effectiveToUtc, DateTime changedAtUtc)
    {
        EnsureNotSuspended();
        var price = SupplierProductPrice.Create(Id, productId, productUnitId, unitPurchasePrice, effectiveFromUtc, effectiveToUtc);
        if (_productPrices.Any(x => x.IsActive && x.Overlaps(price)))
            throw new RuleViolationException("Supplier.PricePeriodOverlap", "Active supplier/product/unit price periods cannot overlap.");
        // The start of a cancelled price stays reserved, as its unique index requires.
        if (_productPrices.Any(x => x.IsForSameUnit(price) && x.EffectiveFromUtc == effectiveFromUtc))
            throw new RuleViolationException("Supplier.PriceStartUsed", "A cancelled price already uses this start time.");
        _productPrices.Add(price);
        MarkUpdated(changedAtUtc);
    }
    /// <summary>Closes an open price, so that the next one can start at or after this time.</summary>
    public void EndProductPrice(Guid priceId, DateTime effectiveToUtc, DateTime changedAtUtc)
    {
        EnsureNotSuspended();
        RequireChild(_productPrices, priceId, "Supplier.PriceNotFound").EndAt(effectiveToUtc);
        MarkUpdated(changedAtUtc);
    }
    public void DeactivateProductPrice(Guid priceId, DateTime changedAtUtc)
    {
        EnsureNotSuspended();
        RequireChild(_productPrices, priceId, "Supplier.PriceNotFound").Deactivate();
        MarkUpdated(changedAtUtc);
    }
    public void AddProductIdentifier(Guid productId, Guid? productUnitId, string? supplierProductCode, string? supplierBarcode)
    {
        EnsureNotSuspended();
        _productIdentifiers.Add(SupplierProductIdentifier.Create(Id, productId, productUnitId, supplierProductCode, supplierBarcode));
    }
    public void DeactivateProductIdentifier(Guid identifierId)
    {
        EnsureNotSuspended();
        RequireChild(_productIdentifiers, identifierId, "Supplier.IdentifierNotFound").Deactivate();
    }
    /// <summary>
    /// Records the next version and ends the previous one when it starts. It is allowed for a suspended supplier.
    /// </summary>
    public void AddReturnTerms(IReadOnlyCollection<SupplierReturnReason>? acceptedReasons, int? returnWindowDays, string? goodsRequirements,
        string? packagingRequirements, string? expiryRequirements, SupplierReturnTransportCostResponsibility? transport,
        SupplierReturnCompensationMethod? compensation, DateTime effectiveFromUtc, DateTime recordedAtUtc, Guid actorId)
    {
        var previous = _returnTerms.MaxBy(x => x.Version);
        var terms = SupplierReturnTerms.Create(Id, (previous?.Version ?? 0) + 1, acceptedReasons, returnWindowDays, goodsRequirements,
            packagingRequirements, expiryRequirements, transport, compensation, effectiveFromUtc, recordedAtUtc, actorId);
        if (previous is not null)
        {
            if (effectiveFromUtc <= previous.EffectiveFromUtc)
                throw new RuleViolationException("Supplier.ReturnTermsNotLater", "New return terms must start after the latest version.");
            previous.EndAt(effectiveFromUtc);
        }
        _returnTerms.Add(terms);
    }
    public void Approve(Guid actorId, DateTime atUtc)
    {
        if (Status != SupplierStatus.Pending) throw new RuleViolationException("Supplier.NotPending", "Only a pending supplier can be approved.");
        ProcurementInput.EnsureIdentity(actorId, nameof(actorId)); ProcurementInput.EnsureUtc(atUtc, nameof(atUtc));
        Status = SupplierStatus.Approved; ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
    }
    public void Suspend(Guid actorId, DateTime atUtc, string reason)
    {
        if (Status != SupplierStatus.Approved) throw new RuleViolationException("Supplier.NotApproved", "Only an approved supplier can be suspended.");
        ProcurementInput.EnsureIdentity(actorId, nameof(actorId)); ProcurementInput.EnsureUtc(atUtc, nameof(atUtc)); ProcurementInput.EnsureRequiredText(reason, 500, nameof(reason));
        Status = SupplierStatus.Suspended; SuspendedByUserId = actorId; SuspendedAtUtc = atUtc; SuspensionReason = reason;
    }
    public void Reactivate()
    {
        if (Status != SupplierStatus.Suspended) throw new RuleViolationException("Supplier.NotSuspended", "Only a suspended supplier can be reactivated.");
        Status = SupplierStatus.Approved; SuspendedAtUtc = null; SuspendedByUserId = null; SuspensionReason = null;
    }
    // Two parallel price changes would each miss the period of the other, so every price change also changes the
    // supplier row and the second save conflicts.
    private void MarkUpdated(DateTime atUtc) { ProcurementInput.EnsureUtc(atUtc, nameof(atUtc)); UpdatedAtUtc = atUtc; }
    private static T RequireChild<T>(IEnumerable<T> collection, Guid id, string notFoundCode) where T : EntityBase
        => collection.SingleOrDefault(x => x.Id == id)
            ?? throw new RuleViolationException(notFoundCode, "The item does not belong to this supplier.");
    private static void EnsureValidDetails(string legalName, string? email, string? phone, string? address)
    {
        ProcurementInput.EnsureRequiredText(legalName, 200, nameof(legalName)); ProcurementInput.EnsureMaxLength(email, 254, nameof(email));
        ProcurementInput.EnsureMaxLength(phone, 32, nameof(phone)); ProcurementInput.EnsureMaxLength(address, 500, nameof(address));
    }
    private void EnsureNotSuspended() { if (Status == SupplierStatus.Suspended) throw new RuleViolationException("Supplier.Suspended", "A suspended supplier cannot be modified."); }
}
