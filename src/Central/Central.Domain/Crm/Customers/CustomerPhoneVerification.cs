using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Crm.Customers;

/// <summary>
/// الحالات الممكنة لسجل التحقق من هاتف العميل.
/// </summary>
public enum CustomerPhoneVerificationStatus : byte { Pending = 1, Verified = 2, Expired = 3, Failed = 4, Locked = 5 }

/// <summary>
/// سجل تحقق هاتف العميل؛ يحفظ بصمة OTP فقط دون الرمز الصريح.
/// </summary>
public sealed class CustomerPhoneVerification : EntityBase
{
    private byte[] _otpHash = [];
    private CustomerPhoneVerification() { }
    public string PhoneNumber { get; private set; } = string.Empty;
    public byte[] OtpHash => _otpHash.ToArray();
    public string? ProviderReference { get; private set; }
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? VerifiedAtUtc { get; private set; }
    public int AttemptCount { get; private set; }
    public CustomerPhoneVerificationStatus Status { get; private set; } = CustomerPhoneVerificationStatus.Pending;

    internal static CustomerPhoneVerification Create(string phoneNumber, ReadOnlySpan<byte> otpHash,
        string? providerReference, DateTime issuedAtUtc, DateTime expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        if (phoneNumber.Length > 32) throw new ArgumentOutOfRangeException(nameof(phoneNumber));
        if (otpHash.IsEmpty || otpHash.Length > 64) throw new ArgumentOutOfRangeException(nameof(otpHash));
        if (providerReference?.Length > 150) throw new ArgumentOutOfRangeException(nameof(providerReference));
        EnsureUtc(issuedAtUtc, nameof(issuedAtUtc)); EnsureUtc(expiresAtUtc, nameof(expiresAtUtc));
        if (expiresAtUtc <= issuedAtUtc) throw new ArgumentOutOfRangeException(nameof(expiresAtUtc));
        return new CustomerPhoneVerification { PhoneNumber = phoneNumber, _otpHash = otpHash.ToArray(),
            ProviderReference = providerReference, IssuedAtUtc = issuedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }

    internal void RecordFailedAttempt()
    {
        EnsurePending(); AttemptCount = checked(AttemptCount + 1);
    }
    internal void MarkVerified(DateTime atUtc)
    {
        EnsurePending(); EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < IssuedAtUtc || atUtc >= ExpiresAtUtc) throw new InvalidOperationException("Verification is outside its validity period.");
        VerifiedAtUtc = atUtc; Status = CustomerPhoneVerificationStatus.Verified;
    }
    internal void MarkExpired(DateTime atUtc)
    {
        EnsurePending(); EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < ExpiresAtUtc) throw new InvalidOperationException("A verification cannot expire before its expiry time.");
        Status = CustomerPhoneVerificationStatus.Expired;
    }
    internal void MarkFailed() { EnsurePending(); Status = CustomerPhoneVerificationStatus.Failed; }
    internal void Lock() { EnsurePending(); Status = CustomerPhoneVerificationStatus.Locked; }
    private void EnsurePending() { if (Status != CustomerPhoneVerificationStatus.Pending) throw new InvalidOperationException("Only a pending verification can change state."); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
