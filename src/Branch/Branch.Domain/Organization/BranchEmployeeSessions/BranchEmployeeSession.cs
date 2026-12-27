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
    public DateTime? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }
    public bool IsRevoked => RevokedAtUtc.HasValue;

    public static BranchEmployeeSession Create(Guid employeeId, Guid deviceId, Guid branchId,
        BranchAccessSnapshot snapshot, DateTime issuedAtUtc, DateTime lastActivityAtUtc,
        DateTime lastCentralVerifiedAtUtc, DateTime expiresAtUtc)
    {
        Identity(employeeId, nameof(employeeId)); Identity(deviceId, nameof(deviceId)); Identity(branchId, nameof(branchId));
        ArgumentNullException.ThrowIfNull(snapshot);
        Utc(issuedAtUtc, nameof(issuedAtUtc)); Utc(lastActivityAtUtc, nameof(lastActivityAtUtc));
        Utc(lastCentralVerifiedAtUtc, nameof(lastCentralVerifiedAtUtc)); Utc(expiresAtUtc, nameof(expiresAtUtc));
        if (snapshot.BranchId != branchId || !snapshot.ContainsActiveEmployeeAndDevice(employeeId, deviceId, issuedAtUtc))
            throw new InvalidOperationException("Session employee and device must be active in the approved snapshot for this Branch.");
        if (lastActivityAtUtc != issuedAtUtc || lastCentralVerifiedAtUtc > issuedAtUtc || expiresAtUtc <= issuedAtUtc ||
            expiresAtUtc > lastCentralVerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity)
            throw new ArgumentOutOfRangeException(nameof(expiresAtUtc), "Session timestamps exceed the approved validity window.");
        return new() { EmployeeId = employeeId, DeviceId = deviceId, BranchId = branchId,
            BranchAccessSnapshotId = snapshot.Id, IssuedAtUtc = issuedAtUtc, LastActivityAtUtc = lastActivityAtUtc,
            LastCentralVerifiedAtUtc = lastCentralVerifiedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }

    public bool IsValidAt(BranchAccessSnapshot activeSnapshot, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(activeSnapshot); Utc(atUtc, nameof(atUtc));
        return !IsRevoked && atUtc >= IssuedAtUtc && atUtc < ExpiresAtUtc &&
            atUtc < LastCentralVerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity &&
            atUtc < LastActivityAtUtc + IdleTimeout && activeSnapshot.BranchId == BranchId &&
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
        ArgumentNullException.ThrowIfNull(newActiveSnapshot); Utc(atUtc, nameof(atUtc));
        if (IsRevoked || atUtc < IssuedAtUtc || atUtc >= ExpiresAtUtc || atUtc >= LastCentralVerifiedAtUtc + BranchAccessSnapshot.MaximumOfflineValidity ||
            atUtc >= LastActivityAtUtc + IdleTimeout)
            throw new InvalidOperationException("An expired or revoked session cannot be rebound.");
        if (newActiveSnapshot.BranchId != BranchId || !newActiveSnapshot.ContainsActiveEmployeeAndDevice(EmployeeId, DeviceId, atUtc))
            throw new InvalidOperationException("The new snapshot does not contain this active employee and device for the same Branch.");
        BranchAccessSnapshotId = newActiveSnapshot.Id;
    }

    public void Revoke(DateTime atUtc, string reason)
    {
        Utc(atUtc, nameof(atUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 300) throw new ArgumentOutOfRangeException(nameof(reason));
        if (IsRevoked) throw new InvalidOperationException("Session is already revoked.");
        if (atUtc < IssuedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        RevokedAtUtc = atUtc; RevocationReason = reason;
    }

    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
