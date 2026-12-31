using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Crm.Customers;

public enum CustomerStatus : byte { PendingVerification = 1, Active = 2, Suspended = 3, Merged = 4 }

/// <summary>
/// جذر ملف العميل المركزي؛ يفصل بيانات الملف عن Identity ويفرض التحقق من الهاتف قبل التفعيل.
/// </summary>
public sealed class Customer : AggregateRoot
{
    private readonly List<CustomerPhoneVerification> _phoneVerifications = [];
    private Customer() { }
    public Guid UserId { get; private set; }
    public string CustomerNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string NormalizedPhone { get; private set; } = string.Empty;
    public DateTime? PhoneVerifiedAtUtc { get; private set; }
    public string? Email { get; private set; }
    public CustomerStatus Status { get; private set; } = CustomerStatus.PendingVerification;
    public IReadOnlyCollection<CustomerPhoneVerification> GetPhoneVerifications() => _phoneVerifications.AsReadOnly();

    public static Customer Create(Guid userId, string customerNumber, string fullName, string normalizedPhone, DateTime createdAtUtc, string? email = null)
    {
        EnsureIdentity(userId, nameof(userId)); EnsureRequiredText(customerNumber, 40, nameof(customerNumber)); EnsureRequiredText(fullName, 200, nameof(fullName));
        EnsureRequiredText(normalizedPhone, 32, nameof(normalizedPhone)); EnsureMaxLength(email, 254, nameof(email)); EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new Customer { UserId = userId, CustomerNumber = customerNumber, FullName = fullName,
            NormalizedPhone = normalizedPhone, Email = email, CreatedAtUtc = createdAtUtc };
    }
    public void UpdateProfile(string fullName, string? email)
    {
        if (Status is CustomerStatus.Merged) throw new InvalidOperationException("A merged customer profile cannot be modified.");
        EnsureRequiredText(fullName, 200, nameof(fullName)); EnsureMaxLength(email, 254, nameof(email)); FullName = fullName; Email = email;
    }
    public CustomerPhoneVerification IssuePhoneVerification(string phoneNumber, ReadOnlySpan<byte> otpHash,
        string? providerReference, DateTime issuedAtUtc, DateTime expiresAtUtc)
    {
        if (Status != CustomerStatus.PendingVerification) throw new InvalidOperationException("Phone verification can be issued only for a pending customer.");
        if (!string.Equals(NormalizedPhone, phoneNumber, StringComparison.Ordinal))
            throw new InvalidOperationException("Verification phone must match the customer's normalized phone.");
        var verification = CustomerPhoneVerification.Create(phoneNumber, otpHash, providerReference, issuedAtUtc, expiresAtUtc);
        _phoneVerifications.Add(verification);
        return verification;
    }
    public void RecordPhoneVerificationFailure(Guid verificationId) => FindPendingVerification(verificationId).RecordFailedAttempt();
    public void FailPhoneVerification(Guid verificationId) => FindPendingVerification(verificationId).MarkFailed();
    public void LockPhoneVerification(Guid verificationId) => FindPendingVerification(verificationId).Lock();
    public void ExpirePhoneVerification(Guid verificationId, DateTime expiredAtUtc) => FindPendingVerification(verificationId).MarkExpired(expiredAtUtc);
    public void CompletePhoneVerification(Guid verificationId, DateTime verifiedAtUtc)
    {
        if (Status != CustomerStatus.PendingVerification) throw new InvalidOperationException("Only a pending customer can complete phone verification.");
        var verification = FindPendingVerification(verificationId);
        if (!string.Equals(verification.PhoneNumber, NormalizedPhone, StringComparison.Ordinal))
            throw new InvalidOperationException("Verification must target the customer's current normalized phone.");
        verification.MarkVerified(verifiedAtUtc);
        PhoneVerifiedAtUtc = verifiedAtUtc;
        Status = CustomerStatus.Active;
    }
    public void Suspend()
    {
        if (Status != CustomerStatus.Active) throw new InvalidOperationException("Only an active customer can be suspended.");
        Status = CustomerStatus.Suspended;
    }
    public void Reactivate()
    {
        if (Status != CustomerStatus.Suspended || PhoneVerifiedAtUtc is null) throw new InvalidOperationException("Only a verified suspended customer can be reactivated.");
        Status = CustomerStatus.Active;
    }
    public void MarkMerged()
    {
        if (Status == CustomerStatus.Merged) throw new InvalidOperationException("Customer is already merged.");
        Status = CustomerStatus.Merged;
    }
    private CustomerPhoneVerification FindPendingVerification(Guid id) => id == Guid.Empty
        ? throw new ArgumentException("Verification identity cannot be empty.", nameof(id))
        : _phoneVerifications.SingleOrDefault(x => x.Id == id && x.Status == CustomerPhoneVerificationStatus.Pending)
          ?? throw new InvalidOperationException("Pending verification does not belong to this customer.");
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureMaxLength(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
