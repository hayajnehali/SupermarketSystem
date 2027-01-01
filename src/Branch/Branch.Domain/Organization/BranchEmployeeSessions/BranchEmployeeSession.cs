using Branch.Domain.Organization.BranchAccessSnapshots;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Organization.BranchEmployeeSessions;

/// <summary>
/// جلسة موظف محلية في الفرع تربط الموظف والجهاز بلقطة نشطة وتفرض حدود الخمول ومدة الاتصال.
/// </summary>
public sealed class BranchEmployeeSession : AggregateRoot
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);
    private BranchEmployeeSession() { }

    public Guid EmployeeId { get; private set; }
    public Guid DeviceId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid BranchAccessSnapshotId { get; private set; }
    public DateTime IssuedAtUtc { get; private set; }
    public DateTime LastActivityAtUtc { get; private set; }
    public DateTime LastCentralVerifiedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    /// <summary>The branch checked the password itself, because Central could not be reached (TD-65).</summary>
    public bool SignedInOffline { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }
    public bool IsRevoked => RevokedAtUtc.HasValue;

    public static BranchEmployeeSession Create(Guid employeeId, Guid deviceId, Guid branchId,
        BranchAccessSnapshot snapshot, DateTime issuedAtUtc, DateTime lastCentralVerifiedAtUtc, DateTime expiresAtUtc, bool signedInOffline = false)
    {
        EnsureIdentity(employeeId, nameof(employeeId)); EnsureIdentity(deviceId, nameof(deviceId)); EnsureIdentity(branchId, nameof(branchId));
        ArgumentNullException.ThrowIfNull(snapshot);
        EnsureUtc(issuedAtUtc, nameof(issuedAtUtc));
        EnsureUtc(lastCentralVerifiedAtUtc, nameof(lastCentralVerifiedAtUtc)); EnsureUtc(expiresAtUtc, nameof(expiresAtUtc));
        if (snapshot.BranchId != branchId || !snapshot.ContainsActiveEmployeeAndDevice(employeeId, deviceId, issuedAtUtc))
            throw new InvalidOperationException("Session employee and device must be active in the approved snapshot for this Branch.");
        if (lastCentralVerifiedAtUtc > issuedAtUtc || expiresAtUtc <= issuedAtUtc ||
            expiresAtUtc > lastCentralVerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity)
            throw new ArgumentOutOfRangeException(nameof(expiresAtUtc), "Session timestamps exceed the approved validity window.");
        // The employee signs in, so the session itself names its creator; the branch knows employees and no Central accounts.
        return new() { EmployeeId = employeeId, DeviceId = deviceId, BranchId = branchId,
            BranchAccessSnapshotId = snapshot.Id, IssuedAtUtc = issuedAtUtc, LastActivityAtUtc = issuedAtUtc,
            LastCentralVerifiedAtUtc = lastCentralVerifiedAtUtc, ExpiresAtUtc = expiresAtUtc,
            SignedInOffline = signedInOffline, CreatedByUserId = employeeId };
    }

    public bool IsValidAt(BranchAccessSnapshot activeSnapshot, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(activeSnapshot); EnsureUtc(atUtc, nameof(atUtc));
        return !IsRevoked && IsWithinLimitsAt(atUtc) && activeSnapshot.BranchId == BranchId &&
            activeSnapshot.Id == BranchAccessSnapshotId && activeSnapshot.ContainsActiveEmployeeAndDevice(EmployeeId, DeviceId, atUtc);
    }

    public void RecordActivity(BranchAccessSnapshot activeSnapshot, DateTime atUtc)
    {
        if (!IsValidAt(activeSnapshot, atUtc)) throw new InvalidOperationException("An expired, revoked or unapproved session cannot be refreshed.");
        if (atUtc < LastActivityAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc), "Activity time cannot move backwards.");
        LastActivityAtUtc = atUtc;
    }

    public void RebindTo(BranchAccessSnapshot newActiveSnapshot, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(newActiveSnapshot); EnsureUtc(atUtc, nameof(atUtc));
        if (IsRevoked || !IsWithinLimitsAt(atUtc))
            throw new InvalidOperationException("An expired or revoked session cannot be rebound.");
        if (newActiveSnapshot.BranchId != BranchId || !newActiveSnapshot.ContainsActiveEmployeeAndDevice(EmployeeId, DeviceId, atUtc))
            throw new InvalidOperationException("The new snapshot does not contain this active employee and device for the same Branch.");
        BranchAccessSnapshotId = newActiveSnapshot.Id;
    }

    /// <summary>
    /// Moves the session to a newly activated snapshot, or ends it when it is over or its employee or device is no
    /// longer active (TD-41, section 3.4). No time limit is extended.
    /// </summary>
    public void ContinueWith(BranchAccessSnapshot newActiveSnapshot, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(newActiveSnapshot); EnsureUtc(atUtc, nameof(atUtc));
        var revokedAt = atUtc < IssuedAtUtc ? IssuedAtUtc : atUtc;
        if (!IsWithinLimitsAt(atUtc))
            Revoke(revokedAt, "The session ended.");
        else if (newActiveSnapshot.BranchId != BranchId || !newActiveSnapshot.ContainsActiveEmployeeAndDevice(EmployeeId, DeviceId, atUtc))
            Revoke(revokedAt, "The employee or the device is no longer active in the branch.");
        else
            RebindTo(newActiveSnapshot, atUtc);
    }

    public void Revoke(DateTime atUtc, string reason)
    {
        EnsureUtc(atUtc, nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 300) throw new ArgumentOutOfRangeException(nameof(reason));
        if (IsRevoked) throw new InvalidOperationException("Session is already revoked.");
        if (atUtc < IssuedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        RevokedAtUtc = atUtc; RevocationReason = reason;
    }

    private bool IsWithinLimitsAt(DateTime atUtc)
        => atUtc >= IssuedAtUtc && atUtc < ExpiresAtUtc &&
            atUtc < LastCentralVerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity &&
            atUtc < LastActivityAtUtc + IdleTimeout;

    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
