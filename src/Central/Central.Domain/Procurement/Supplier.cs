using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Procurement;

public enum SupplierStatus : byte { Pending = 1, Approved = 2, Suspended = 3 }

/// <summary>
/// جهة اتصال مملوكة للمورد؛ تديرها Supplier لضمان جهة اتصال أساسية نشطة واحدة.
/// </summary>
public sealed class SupplierContact : EntityBase
{
    private SupplierContact() { }
    public string ContactName { get; private set; } = string.Empty;
    public string? Position { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsActive { get; private set; } = true;
    internal static SupplierContact Create(string name, string? position, string? phone, string? email, bool primary)
    {
        Required(name, 150, nameof(name)); Optional(position, 100, nameof(position)); Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email));
        return new SupplierContact { ContactName = name, Position = position, Phone = phone, Email = email, IsPrimary = primary };
    }
    internal void SetPrimary(bool value) => IsPrimary = value;
    internal void Deactivate() { if (!IsActive) throw new InvalidOperationException("Contact is already inactive."); IsActive = false; IsPrimary = false; }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
}

/// <summary>
/// جذر تجميع المورد المركزي؛ يدير الاعتماد والإيقاف وجهات الاتصال ويحفظ السجل التاريخي.
/// </summary>
public sealed class Supplier : AggregateRoot
{
    private readonly List<SupplierContact> _contacts = [];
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
    public IReadOnlyCollection<SupplierContact> Contacts => _contacts.AsReadOnly();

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
        if (primary && _contacts.Any(x => x.IsActive && x.IsPrimary)) throw new InvalidOperationException("Only one active primary contact is allowed.");
        _contacts.Add(SupplierContact.Create(name, position, phone, email, primary));
    }
    public void SetPrimaryContact(Guid contactId)
    {
        EnsureNotSuspended();
        var target = FindContact(contactId);
        foreach (var contact in _contacts.Where(x => x.IsActive)) contact.SetPrimary(contact.Id == target.Id);
    }
    public void DeactivateContact(Guid contactId) => FindContact(contactId).Deactivate();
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
    private void EnsureNotSuspended() { if (Status == SupplierStatus.Suspended) throw new InvalidOperationException("A suspended supplier cannot be modified."); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
