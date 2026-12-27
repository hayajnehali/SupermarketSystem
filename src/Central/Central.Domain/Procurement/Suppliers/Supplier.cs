using Central.Domain.Procurement.Enums;
using Supermarket.Domain.Shared.Entities;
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
        Required(name, 150, nameof(name)); Optional(position, 100, nameof(position)); Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email));
        return new SupplierContact { SupplierId = supplierId, ContactName = name, Position = position, Phone = phone, Email = email };
    }
    internal void Deactivate() { if (!IsActive) throw new InvalidOperationException("Contact is already inactive."); IsActive = false; }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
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
        Utc(fromUtc, nameof(fromUtc)); ValidatePeriod(fromUtc, toUtc); ValidatePayload(termsPayload);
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
        if (toUtc.HasValue) { Utc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// سعر مؤرخ يقدمه المورد لمنتج.
/// </summary>
public sealed class SupplierProductPrice : EntityBase
{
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
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and unit identities are required.");
        if (price < 0 || decimal.Round(price, 3) != price) throw new ArgumentOutOfRangeException(nameof(price));
        Utc(fromUtc, nameof(fromUtc));
        if (toUtc.HasValue) { Utc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
        return new() { SupplierId = supplierId, ProductId = productId, ProductUnitId = unitId, UnitPurchasePrice = price,
            EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }
    internal bool Overlaps(SupplierProductPrice other) => ProductId == other.ProductId && ProductUnitId == other.ProductUnitId &&
        EffectiveFromUtc < (other.EffectiveToUtc ?? DateTime.MaxValue) && other.EffectiveFromUtc < (EffectiveToUtc ?? DateTime.MaxValue);
    internal void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Supplier product price is already inactive.");
        IsActive = false;
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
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
        if (productId == Guid.Empty || unitId == Guid.Empty) throw new ArgumentException("Product and optional unit identities must be valid.");
        Optional(supplierCode, 80, nameof(supplierCode)); Optional(barcode, 64, nameof(barcode));
        if (string.IsNullOrWhiteSpace(supplierCode) && string.IsNullOrWhiteSpace(barcode))
            throw new ArgumentException("At least one supplier product code or barcode is required.");
        return new() { SupplierId = supplierId, ProductId = productId, ProductUnitId = unitId, SupplierProductCode = supplierCode, SupplierBarcode = barcode };
    }
    internal void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Supplier product identifier is already inactive.");
        IsActive = false;
    }
    private static void Optional(string? value, int max, string name)
    {
        if (value is { Length: > 0 } && string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Whitespace-only identifiers are invalid and values are not rewritten.", name);
        if (value?.Length > max) throw new ArgumentOutOfRangeException(name);
    }
}

/// <summary>
/// نسخة مؤرخة من شروط الإرجاع الخاصة بالمورد.
/// </summary>
public sealed class SupplierReturnTerms : EntityBase
{
    private SupplierReturnTerms() { }
    public Guid SupplierId { get; private set; }
    public int Version { get; private set; }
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

    internal static SupplierReturnTerms Create(Guid supplierId, int version, string? acceptedReasons, int? returnWindowDays,
        string? goodsRequirements, string? packagingRequirements, string? expiryRequirements,
        SupplierReturnTransportCostResponsibility? transport, SupplierReturnCompensationMethod? compensation,
        DateTime fromUtc, DateTime? toUtc, DateTime recordedAtUtc, Guid actorId)
    {
        if (version <= 0) throw new ArgumentOutOfRangeException(nameof(version));
        if (returnWindowDays < 0) throw new ArgumentOutOfRangeException(nameof(returnWindowDays));
        if (goodsRequirements?.Length > 1000 || packagingRequirements?.Length > 1000 || expiryRequirements?.Length > 1000)
            throw new ArgumentOutOfRangeException(nameof(goodsRequirements));
        if (transport.HasValue && !Enum.IsDefined(transport.Value)) throw new ArgumentOutOfRangeException(nameof(transport));
        if (compensation.HasValue && !Enum.IsDefined(compensation.Value)) throw new ArgumentOutOfRangeException(nameof(compensation));
        ValidateAcceptedReasons(acceptedReasons);
        Utc(fromUtc, nameof(fromUtc)); Utc(recordedAtUtc, nameof(recordedAtUtc));
        if (toUtc.HasValue) { Utc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
        if (actorId == Guid.Empty) throw new ArgumentException("Recording actor identity cannot be empty.", nameof(actorId));
        return new() { SupplierId = supplierId, Version = version, AcceptedReasons = acceptedReasons, ReturnWindowDays = returnWindowDays,
            GoodsConditionRequirements = goodsRequirements, PackagingRequirements = packagingRequirements,
            ExpiryRequirements = expiryRequirements, TransportCostResponsibility = transport,
            CompensationMethod = compensation, EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc,
            RecordedAtUtc = recordedAtUtc, RecordedByUserId = actorId };
    }

    private static void ValidateAcceptedReasons(string? json)
    {
        if (json is null) return;
        if (Encoding.Unicode.GetByteCount(json) > 16384) throw new ArgumentOutOfRangeException(nameof(json));
        using var document = JsonDocument.Parse(json); var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || version.GetInt32() != 1 ||
            !root.TryGetProperty("acceptedReasonCodes", out var reasons) || reasons.ValueKind != JsonValueKind.Array)
            throw new ArgumentException("Accepted reasons must use the version-1 envelope.", nameof(json));
        var codes = new HashSet<byte>();
        foreach (var reason in reasons.EnumerateArray())
        {
            if (!reason.TryGetByte(out var code) || code is < 1 or > 7 || !codes.Add(code))
                throw new ArgumentException("Accepted reason codes must be unique registered values from 1 through 7.", nameof(json));
        }
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// مسؤولية تكاليف النقل الواردة في شروط إرجاع المورد.
/// </summary>
public enum SupplierReturnTransportCostResponsibility : byte { Supplier = 1, Supermarket = 2, AgreedPerCase = 3 }

/// <summary>
/// جذر تجميع المورد المركزي؛ يدير الاعتماد والإيقاف وجهات الاتصال ويحفظ السجل التاريخي.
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
        Required(supplierCode, 40, nameof(supplierCode)); Required(legalName, 200, nameof(legalName));
        Optional(email, 254, nameof(email)); Optional(phone, 32, nameof(phone)); Optional(address, 500, nameof(address));
        return new Supplier { SupplierCode = supplierCode, LegalName = legalName, ContactEmail = email, ContactPhone = phone, Address = address };
    }
    public void UpdateDetails(string legalName, string? email, string? phone, string? address)
    {
        EnsureNotSuspended(); Required(legalName, 200, nameof(legalName)); Optional(email, 254, nameof(email));
        Optional(phone, 32, nameof(phone)); Optional(address, 500, nameof(address));
        LegalName = legalName; ContactEmail = email; ContactPhone = phone; Address = address;
    }
    public void AddContact(string name, string? position, string? phone, string? email, bool primary)
    {
        EnsureNotSuspended();
        if (primary && PrimaryContactId.HasValue) throw new InvalidOperationException("Only one active primary contact is allowed.");
        var contact = SupplierContact.Create(Id, name, position, phone, email);
        _contacts.Add(contact);
        if (primary) PrimaryContactId = contact.Id;
    }
    public void SetPrimaryContact(Guid contactId)
    {
        EnsureNotSuspended();
        var target = FindContact(contactId);
        if (!target.IsActive) throw new InvalidOperationException("An inactive contact cannot be primary.");
        PrimaryContactId = target.Id;
    }
    public void DeactivateContact(Guid contactId)
    {
        FindContact(contactId).Deactivate();
        if (PrimaryContactId == contactId) PrimaryContactId = null;
    }
    public void AddProductTerms(Guid productId, DateTime effectiveFromUtc, DateTime? effectiveToUtc = null, string? termsPayload = null)
    {
        var terms = SupplierProductTerms.Create(Id, productId, effectiveFromUtc, effectiveToUtc, termsPayload);
        if (_productTerms.Any(x => x.IsActive && x.Overlaps(terms))) throw new InvalidOperationException("Active supplier/product terms periods cannot overlap.");
        _productTerms.Add(terms);
    }
    public void DeactivateProductTerms(Guid termsId) => Find(_productTerms, termsId, "Terms").Deactivate();
    public void AddProductPrice(Guid productId, Guid productUnitId, decimal unitPurchasePrice, DateTime effectiveFromUtc, DateTime? effectiveToUtc = null)
    {
        var price = SupplierProductPrice.Create(Id, productId, productUnitId, unitPurchasePrice, effectiveFromUtc, effectiveToUtc);
        if (_productPrices.Any(x => x.IsActive && x.Overlaps(price))) throw new InvalidOperationException("Active supplier/product/unit price periods cannot overlap.");
        _productPrices.Add(price);
    }
    public void DeactivateProductPrice(Guid priceId) => Find(_productPrices, priceId, "Price").Deactivate();
    public void AddProductIdentifier(Guid productId, Guid? productUnitId, string? supplierProductCode, string? supplierBarcode)
        => _productIdentifiers.Add(SupplierProductIdentifier.Create(Id, productId, productUnitId, supplierProductCode, supplierBarcode));
    public void DeactivateProductIdentifier(Guid identifierId) => Find(_productIdentifiers, identifierId, "Identifier").Deactivate();
    public void AddReturnTerms(int version, string? acceptedReasons, int? returnWindowDays, string? goodsRequirements,
        string? packagingRequirements, string? expiryRequirements, SupplierReturnTransportCostResponsibility? transport,
        SupplierReturnCompensationMethod? compensation, DateTime effectiveFromUtc, DateTime? effectiveToUtc,
        DateTime recordedAtUtc, Guid actorId)
    {
        if (_returnTerms.Any(x => x.Version == version)) throw new InvalidOperationException("Supplier return-terms version already exists.");
        _returnTerms.Add(SupplierReturnTerms.Create(Id, version, acceptedReasons, returnWindowDays, goodsRequirements,
            packagingRequirements, expiryRequirements, transport, compensation, effectiveFromUtc, effectiveToUtc, recordedAtUtc, actorId));
    }
    public void Approve(Guid actorId, DateTime atUtc)
    {
        if (Status != SupplierStatus.Pending) throw new InvalidOperationException("Only a pending supplier can be approved.");
        Identity(actorId, nameof(actorId)); Utc(atUtc, nameof(atUtc)); Status = SupplierStatus.Approved; ApprovedByUserId = actorId; ApprovedAtUtc = atUtc;
    }
    public void Suspend(Guid actorId, DateTime atUtc, string reason)
    {
        if (Status != SupplierStatus.Approved) throw new InvalidOperationException("Only an approved supplier can be suspended.");
        Identity(actorId, nameof(actorId)); Utc(atUtc, nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        Status = SupplierStatus.Suspended; SuspendedByUserId = actorId; SuspendedAtUtc = atUtc; SuspensionReason = reason;
    }
    public void Reactivate()
    {
        if (Status != SupplierStatus.Suspended) throw new InvalidOperationException("Only a suspended supplier can be reactivated.");
        Status = SupplierStatus.Approved; SuspendedAtUtc = null; SuspendedByUserId = null; SuspensionReason = null;
    }
    private SupplierContact FindContact(Guid id) => id == Guid.Empty ? throw new ArgumentException("Contact identity cannot be empty.", nameof(id)) :
        _contacts.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Contact does not belong to this supplier.");
    private static T Find<T>(IEnumerable<T> collection, Guid id, string name) where T : EntityBase => id == Guid.Empty
        ? throw new ArgumentException($"{name} identity cannot be empty.", nameof(id))
        : collection.SingleOrDefault(x => x.Id == id) ?? throw new InvalidOperationException($"{name} does not belong to this supplier.");
    private void EnsureNotSuspended() { if (Status == SupplierStatus.Suspended) throw new InvalidOperationException("A suspended supplier cannot be modified."); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
