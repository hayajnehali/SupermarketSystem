using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Organization.EmployeeSessions;

/// <summary>
/// حدث تغيير فرع الجلسة؛ قيمة تعاد إلى Application لتسجيل التدقيق ولا تحفظ كبديل عن سجل Audit المركزي.
/// </summary>
public sealed record EmployeeSessionBranchChange(Guid PreviousBranchId, Guid NewBranchId, Guid ActorUserId, DateTime ChangedAtUtc);

/// <summary>
/// جذر جلسة الموظف المركزية؛ يفرض مهلة خمول 30 دقيقة وسقف تحقق مركزي مستقل قدره 24 ساعة وانتهاءً مطلقاً.
/// </summary>
public sealed class EmployeeSession : AggregateRoot
{
    private EmployeeSession() { }
    public Guid EmployeeId { get; private set; }
    public Guid IdentityUserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid ActiveBranchId { get; private set; }
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime LastActivityAtUtc { get; private set; }
    public DateTime LastCentralVerifiedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedByUserId { get; private set; }
    public string? RevocationReason { get; private set; }

    public static EmployeeSession Issue(Guid employeeId, Guid identityUserId, Guid? deviceId, Guid activeBranchId,
        DateTime issuedAtUtc, DateTime lastCentralVerifiedAtUtc, DateTime expiresAtUtc)
    {
        if (employeeId == Guid.Empty || identityUserId == Guid.Empty || activeBranchId == Guid.Empty || deviceId == Guid.Empty)
            throw new ArgumentException("Required employee/user/branch and optional device identities must be valid.");
        Utc(issuedAtUtc, nameof(issuedAtUtc)); Utc(lastCentralVerifiedAtUtc, nameof(lastCentralVerifiedAtUtc)); Utc(expiresAtUtc, nameof(expiresAtUtc));
        if (lastCentralVerifiedAtUtc < issuedAtUtc || expiresAtUtc <= issuedAtUtc || lastCentralVerifiedAtUtc >= expiresAtUtc)
            throw new ArgumentException("Session issue, Central verification and absolute expiry timestamps are inconsistent.");
        return new EmployeeSession { EmployeeId = employeeId, IdentityUserId = identityUserId, DeviceId = deviceId,
            ActiveBranchId = activeBranchId, IssuedAtUtc = issuedAtUtc, LastActivityAtUtc = issuedAtUtc,
            LastCentralVerifiedAtUtc = lastCentralVerifiedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }
    public void EnsureValidAt(DateTime atUtc)
    {
        Utc(atUtc, nameof(atUtc)); EnsureNotRevoked();
        if (atUtc >= ExpiresAtUtc) throw new InvalidOperationException("Absolute session expiry has been reached.");
        if (atUtc - LastActivityAtUtc >= TimeSpan.FromMinutes(30)) throw new InvalidOperationException("Session idle timeout has been reached.");
        if (atUtc - LastCentralVerifiedAtUtc >= TimeSpan.FromHours(24)) throw new InvalidOperationException("Central verification validity has expired.");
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
        if (newBranchId == Guid.Empty || actorUserId == Guid.Empty) throw new ArgumentException("New branch and actor identities are required.");
        if (newBranchId == ActiveBranchId) throw new InvalidOperationException("Session already uses this branch.");
        var change = new EmployeeSessionBranchChange(ActiveBranchId, newBranchId, actorUserId, changedAtUtc);
        ActiveBranchId = newBranchId; LastActivityAtUtc = changedAtUtc;
        return change;
    }
    public void Revoke(Guid actorUserId, DateTime revokedAtUtc, string reason)
    {
        EnsureNotRevoked();
        if (actorUserId == Guid.Empty) throw new ArgumentException("Revoking actor identity cannot be empty.", nameof(actorUserId));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 300) throw new ArgumentOutOfRangeException(nameof(reason));
        Utc(revokedAtUtc, nameof(revokedAtUtc));
        if (revokedAtUtc < IssuedAtUtc) throw new ArgumentOutOfRangeException(nameof(revokedAtUtc));
        RevokedAtUtc = revokedAtUtc; RevokedByUserId = actorUserId; RevocationReason = reason;
    }
    private void EnsureNotRevoked() { if (RevokedAtUtc.HasValue) throw new InvalidOperationException("Session has been revoked."); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
