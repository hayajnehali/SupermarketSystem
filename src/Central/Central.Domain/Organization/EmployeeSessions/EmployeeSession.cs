using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Central.Domain.Organization.EmployeeSessions;

/// <summary>
/// حدث تغيير فرع الجلسة؛ قيمة تعاد إلى Application لتسجيل التدقيق ولا تحفظ كبديل عن سجل Audit المركزي.
/// </summary>
public sealed record EmployeeSessionBranchChange(Guid? PreviousBranchId, Guid NewBranchId, Guid ActorUserId, DateTime ChangedAtUtc);

/// <summary>
/// جذر جلسة الموظف المركزية؛ يفرض مهلة خمول 30 دقيقة وسقف تحقق مركزي مستقل قدره 24 ساعة وانتهاءً مطلقاً.
/// </summary>
public sealed class EmployeeSession : AggregateRoot
{
    /// <summary>A session without activity for this long is no longer valid.</summary>
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    private EmployeeSession() { }
    public Guid EmployeeId { get; private set; }
    public Guid IdentityUserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    /// <summary>The one active branch, or null for a session of central administration, which belongs to no branch.</summary>
    public Guid? ActiveBranchId { get; private set; }
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime LastActivityAtUtc { get; private set; }
    public DateTime LastCentralVerifiedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedByUserId { get; private set; }
    public string? RevocationReason { get; private set; }

    public static EmployeeSession Issue(Guid employeeId, Guid identityUserId, Guid? deviceId, Guid? activeBranchId,
        DateTime issuedAtUtc, DateTime lastCentralVerifiedAtUtc, DateTime expiresAtUtc)
    {
        if (employeeId == Guid.Empty || identityUserId == Guid.Empty || activeBranchId == Guid.Empty || deviceId == Guid.Empty)
            throw new ArgumentException("Required employee/user and optional branch/device identities must be valid.");
        EnsureUtc(issuedAtUtc, nameof(issuedAtUtc)); EnsureUtc(lastCentralVerifiedAtUtc, nameof(lastCentralVerifiedAtUtc)); EnsureUtc(expiresAtUtc, nameof(expiresAtUtc));
        if (lastCentralVerifiedAtUtc < issuedAtUtc || expiresAtUtc <= issuedAtUtc || lastCentralVerifiedAtUtc >= expiresAtUtc)
            throw new ArgumentException("Session issue, Central verification and absolute expiry timestamps are inconsistent.");
        // The employee signs in, so the session itself names its creator; no actor is authenticated yet.
        return new EmployeeSession { EmployeeId = employeeId, IdentityUserId = identityUserId, DeviceId = deviceId,
            ActiveBranchId = activeBranchId, IssuedAtUtc = issuedAtUtc, LastActivityAtUtc = issuedAtUtc,
            LastCentralVerifiedAtUtc = lastCentralVerifiedAtUtc, ExpiresAtUtc = expiresAtUtc, CreatedByUserId = identityUserId };
    }
    public void EnsureValidAt(DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc)); EnsureNotRevoked();
        if (atUtc >= ExpiresAtUtc) throw new RuleViolationException("EmployeeSession.Expired", "Absolute session expiry has been reached.");
        if (atUtc - LastActivityAtUtc >= IdleTimeout) throw new RuleViolationException("EmployeeSession.Idle", "Session idle timeout has been reached.");
        if (atUtc - LastCentralVerifiedAtUtc >= TimeSpan.FromHours(24)) throw new RuleViolationException("EmployeeSession.VerificationExpired", "Central verification validity has expired.");
    }
    public void RecordAuthenticatedActivity(DateTime atUtc)
    {
        EnsureValidAt(atUtc);
        LastActivityAtUtc = atUtc;
    }
    public void RefreshCentralVerification(DateTime verifiedAtUtc)
    {
        EnsureValidAt(verifiedAtUtc);
        if (verifiedAtUtc < LastCentralVerifiedAtUtc) throw new ArgumentOutOfRangeException(nameof(verifiedAtUtc));
        LastCentralVerifiedAtUtc = verifiedAtUtc; LastActivityAtUtc = verifiedAtUtc;
    }
    public EmployeeSessionBranchChange ChangeActiveBranch(Guid newBranchId, Guid actorUserId, DateTime changedAtUtc)
    {
        EnsureValidAt(changedAtUtc);
        if (newBranchId == Guid.Empty || actorUserId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "New branch and actor identities are required.");
        if (newBranchId == ActiveBranchId) throw new RuleViolationException("EmployeeSession.SameBranch", "Session already uses this branch.");
        var change = new EmployeeSessionBranchChange(ActiveBranchId, newBranchId, actorUserId, changedAtUtc);
        ActiveBranchId = newBranchId; LastActivityAtUtc = changedAtUtc;
        return change;
    }
    public void Revoke(Guid actorUserId, DateTime revokedAtUtc, string reason)
    {
        EnsureNotRevoked();
        if (actorUserId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Revoking actor identity cannot be empty.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(reason)) throw new InvalidInputException(ValidationMessageKeys.Required, "The reason is required.", nameof(reason));
        if (reason.Length > 300) throw new InvalidInputException(ValidationMessageKeys.TooLong, "The reason cannot exceed 300 characters.", nameof(reason), 300);
        EnsureUtc(revokedAtUtc, nameof(revokedAtUtc));
        if (revokedAtUtc < IssuedAtUtc) throw new ArgumentOutOfRangeException(nameof(revokedAtUtc));
        RevokedAtUtc = revokedAtUtc; RevokedByUserId = actorUserId; RevocationReason = reason;
    }
    private void EnsureNotRevoked() { if (RevokedAtUtc.HasValue) throw new RuleViolationException("EmployeeSession.Revoked", "Session has been revoked."); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}
