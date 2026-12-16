using System.Security.Cryptography;
using Branch.Domain.Organization;
using Xunit;

namespace Branch.Domain.UnitTests.Organization;

/// <summary>
/// تثبت صلاحية الجلسة المحلية وحدودها، وإعادة ربطها باللقطة الجديدة دون تمديد أي مهلة.
/// </summary>
public sealed class BranchEmployeeSessionTests
{
    private static readonly DateTime Verified = new(2026, 12, 16, 8, 0, 0, DateTimeKind.Utc);

    private static BranchAccessSnapshot ActiveSnapshot(Guid branchId, Guid employeeId, Guid deviceId, long version)
    {
        var payload = System.Text.Encoding.UTF8.GetBytes($"snapshot-{version}");
        var snapshot = BranchAccessSnapshot.Receive(branchId, version, Verified, Verified, Verified.AddMinutes(1),
            Verified.AddHours(24), payload, SHA256.HashData(payload));
        snapshot.AddEmployee(employeeId, "E-1", "موظف", SnapshotEmploymentStatus.Active, Verified);
        snapshot.AddDevice(deviceId, "POS-1", SnapshotDeviceType.Pos, SnapshotDeviceStatus.Active, null, Verified);
        snapshot.Activate(Verified.AddMinutes(2));
        return snapshot;
    }

    [Fact]
    public void Create_RequiresMembershipInActiveBranchSnapshot()
    {
        var branchId = Guid.NewGuid(); var employeeId = Guid.NewGuid(); var deviceId = Guid.NewGuid();
        var snapshot = ActiveSnapshot(branchId, employeeId, deviceId, 1);
        var session = BranchEmployeeSession.Create(employeeId, deviceId, branchId, snapshot,
            Verified.AddMinutes(3), Verified.AddMinutes(3), Verified, Verified.AddHours(12));

        Assert.True(session.IsValidAt(snapshot, Verified.AddMinutes(4)));
        Assert.False(session.IsValidAt(snapshot, Verified.AddMinutes(34)));
    }

    [Fact]
    public void RebindToNewSnapshot_PreservesSessionAndAbsoluteDeadlines()
    {
        var branchId = Guid.NewGuid(); var employeeId = Guid.NewGuid(); var deviceId = Guid.NewGuid();
        var oldSnapshot = ActiveSnapshot(branchId, employeeId, deviceId, 1);
        var newSnapshot = ActiveSnapshot(branchId, employeeId, deviceId, 2);
        var session = BranchEmployeeSession.Create(employeeId, deviceId, branchId, oldSnapshot,
            Verified.AddMinutes(3), Verified.AddMinutes(3), Verified, Verified.AddHours(12));
        var id = session.Id; var expiresAt = session.ExpiresAtUtc; var issuedAt = session.IssuedAtUtc;

        session.RebindTo(newSnapshot, Verified.AddMinutes(4));

        Assert.Equal(id, session.Id);
        Assert.Equal(newSnapshot.Id, session.BranchAccessSnapshotId);
        Assert.Equal(expiresAt, session.ExpiresAtUtc);
        Assert.Equal(issuedAt, session.IssuedAtUtc);
        Assert.True(session.IsValidAt(newSnapshot, Verified.AddMinutes(5)));
        Assert.False(session.IsValidAt(oldSnapshot, Verified.AddMinutes(5)));
    }

    [Fact]
    public void RebindToSnapshot_RejectsMissingOrInactiveEmployeeOrDevice()
    {
        var branchId = Guid.NewGuid(); var employeeId = Guid.NewGuid(); var deviceId = Guid.NewGuid();
        var oldSnapshot = ActiveSnapshot(branchId, employeeId, deviceId, 1);
        var newSnapshot = ActiveSnapshot(branchId, employeeId, Guid.NewGuid(), 2);
        var session = BranchEmployeeSession.Create(employeeId, deviceId, branchId, oldSnapshot,
            Verified.AddMinutes(3), Verified.AddMinutes(3), Verified, Verified.AddHours(12));

        Assert.Throws<InvalidOperationException>(() => session.RebindTo(newSnapshot, Verified.AddMinutes(4)));
    }

    [Fact]
    public void RecordActivity_DoesNotExtendOfflineExpiry()
    {
        var branchId = Guid.NewGuid(); var employeeId = Guid.NewGuid(); var deviceId = Guid.NewGuid();
        var snapshot = ActiveSnapshot(branchId, employeeId, deviceId, 1);
        var session = BranchEmployeeSession.Create(employeeId, deviceId, branchId, snapshot,
            Verified.AddMinutes(3), Verified.AddMinutes(3), Verified, Verified.AddHours(12));
        var expiry = session.ExpiresAtUtc;

        session.RecordActivity(snapshot, Verified.AddMinutes(10));

        Assert.Equal(expiry, session.ExpiresAtUtc);
        Assert.True(session.IsValidAt(snapshot, Verified.AddMinutes(11)));
        Assert.False(session.IsValidAt(snapshot, Verified.AddHours(12)));
    }

    [Fact]
    public void Revoke_IsTerminalAndRequiresReason()
    {
        var branchId = Guid.NewGuid(); var employeeId = Guid.NewGuid(); var deviceId = Guid.NewGuid();
        var snapshot = ActiveSnapshot(branchId, employeeId, deviceId, 1);
        var session = BranchEmployeeSession.Create(employeeId, deviceId, branchId, snapshot,
            Verified.AddMinutes(3), Verified.AddMinutes(3), Verified, Verified.AddHours(12));

        Assert.Throws<ArgumentException>(() => session.Revoke(Verified.AddMinutes(4), " "));
        session.Revoke(Verified.AddMinutes(4), "snapshot removed device");

        Assert.False(session.IsValidAt(snapshot, Verified.AddMinutes(5)));
        Assert.Throws<InvalidOperationException>(() => session.Revoke(Verified.AddMinutes(6), "again"));
    }
}
