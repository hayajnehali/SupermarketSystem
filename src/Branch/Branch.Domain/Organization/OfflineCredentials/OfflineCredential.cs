using Branch.Domain.Organization.BranchAccessSnapshots;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Branch.Domain.Organization.OfflineCredentials;

/// <summary>
/// ما يربط بيانات الفحص بصاحبها ووقتها؛ يدخل في حمايتها، فلا تُنقل إلى موظف آخر ولا يُجدَّد وقتها.
/// </summary>
/// <param name="CentralCheckedAtUtc">The time of the check by the clock of Central, to compare with a password change.</param>
/// <param name="VerifiedAtUtc">The time of the same check by the clock of the branch, to count the 24 hours.</param>
public sealed record OfflineCredentialBinding(
    Guid BranchId, Guid EmployeeId, string UserName, DateTime CentralCheckedAtUtc, DateTime VerifiedAtUtc);

/// <summary>
/// جذر بيانات دخول موظف واحد دون إنترنت؛ يُجدَّد بعد كل دخول يقبله المركز، ويحسب المحاولات الخاطئة ويفرض القفل المؤقت (TD-65).
/// </summary>
public sealed class OfflineCredential : AggregateRoot
{
    /// <summary>The same limits as in Central (TD-56).</summary>
    public const int MaximumFailedAttempts = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    private OfflineCredential() { }
    public Guid BranchId { get; private set; }
    public Guid EmployeeId { get; private set; }
    /// <summary>In the form that ignores the case of letters.</summary>
    public string UserName { get; private set; } = string.Empty;
    /// <summary>Encrypted and signed; the password cannot be read from it.</summary>
    public byte[] ProtectedVerifier { get; private set; } = [];
    public DateTime CentralCheckedAtUtc { get; private set; }
    public DateTime VerifiedAtUtc { get; private set; }
    public int FailedAttempts { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
    public OfflineCredentialBinding Binding => new(BranchId, EmployeeId, UserName, CentralCheckedAtUtc, VerifiedAtUtc);

    /// <summary>The form that Central compares too, so the same input finds the same employee in both.</summary>
    public static string NormalizeUserName(string userName) => userName.Normalize().ToUpperInvariant();

    public static OfflineCredential Create(OfflineCredentialBinding binding, byte[] protectedVerifier)
    {
        ArgumentNullException.ThrowIfNull(binding);
        if (binding.BranchId == Guid.Empty || binding.EmployeeId == Guid.Empty)
            throw new ArgumentException("The branch and employee identities are required.", nameof(binding));
        var credential = new OfflineCredential { BranchId = binding.BranchId, EmployeeId = binding.EmployeeId, CreatedByUserId = binding.EmployeeId };
        credential.Renew(binding, protectedVerifier);
        return credential;
    }

    /// <summary>Central accepted the password again. The earlier attempts and the lock end with it.</summary>
    public void Renew(OfflineCredentialBinding binding, byte[] protectedVerifier)
    {
        ArgumentNullException.ThrowIfNull(binding); ArgumentNullException.ThrowIfNull(protectedVerifier);
        if (binding.BranchId != BranchId || binding.EmployeeId != EmployeeId) throw new ArgumentException("The binding belongs to another employee or branch.", nameof(binding));
        ArgumentException.ThrowIfNullOrWhiteSpace(binding.UserName); if (binding.UserName.Length > 256) throw new ArgumentOutOfRangeException(nameof(binding));
        if (protectedVerifier.Length == 0) throw new ArgumentException("The protected verifier is required.", nameof(protectedVerifier));
        EnsureUtc(binding.CentralCheckedAtUtc); EnsureUtc(binding.VerifiedAtUtc);
        UserName = binding.UserName; CentralCheckedAtUtc = binding.CentralCheckedAtUtc; VerifiedAtUtc = binding.VerifiedAtUtc;
        ProtectedVerifier = protectedVerifier;
        ClearAttempts();
    }

    /// <summary>False when Central checked the password too long ago, or before the password was changed.</summary>
    public bool IsUsableAt(DateTime atUtc, DateTime? passwordChangedAtUtc)
    {
        EnsureUtc(atUtc);
        return atUtc >= VerifiedAtUtc && atUtc < VerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity
            && (passwordChangedAtUtc is not { } changedAt || CentralCheckedAtUtc >= changedAt);
    }

    public bool IsLockedAt(DateTime atUtc)
    {
        EnsureUtc(atUtc);
        return LockedUntilUtc > atUtc;
    }

    /// <summary>
    /// Counts an attempt before the password is checked, so that parallel attempts cannot escape the count. The last
    /// allowed attempt locks the employee; a correct password clears it.
    /// </summary>
    public void CountAttempt(DateTime atUtc)
    {
        if (IsLockedAt(atUtc)) throw new RuleViolationException("EmployeeSession.OfflineLocked", "The employee is temporarily locked.");
        if (LockedUntilUtc is not null) ClearAttempts();
        FailedAttempts++;
        if (FailedAttempts >= MaximumFailedAttempts) LockedUntilUtc = atUtc + LockDuration;
        UpdatedByUserId = EmployeeId;
    }

    public void ClearAttempts() { FailedAttempts = 0; LockedUntilUtc = null; UpdatedByUserId = EmployeeId; }

    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
