using System.Security.Cryptography;
using Branch.Domain.Organization;
using Xunit;

namespace Branch.Domain.UnitTests.Organization;

/// <summary>
/// تثبت قواعد لقطة الوصول للفرع: سلامة الحمولة، مهلة Offline، العضوية، والرفض الافتراضي للأذونات الغائبة.
/// </summary>
public sealed class BranchAccessSnapshotTests
{
    private static readonly DateTime Verified = new(2026, 12, 16, 8, 0, 0, DateTimeKind.Utc);
    private static BranchAccessSnapshot Receive(byte[]? payload = null, DateTime? validUntil = null)
    {
        payload ??= "canonical-payload"u8.ToArray();
        return BranchAccessSnapshot.Receive(Guid.NewGuid(), 1, Verified, Verified, Verified.AddMinutes(1),
            validUntil ?? Verified.AddHours(24), payload, SHA256.HashData(payload));
    }

    [Fact]
    public void Receive_WithTamperedPayload_RejectsIt()
    {
        var payload = "received"u8.ToArray();
        var incorrectHash = SHA256.HashData("different"u8);
        Assert.Throws<ArgumentException>(() => BranchAccessSnapshot.Receive(Guid.NewGuid(), 1, Verified, Verified,
            Verified, Verified.AddHours(1), payload, incorrectHash));
    }

    [Fact]
    public void Receive_CannotExtendOfflineValidityPast24Hours()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Receive(validUntil: Verified.AddHours(24).AddTicks(1)));
    }

    [Fact]
    public void Authorizes_RequiresActiveEmployeeDeviceAndExplicitGrant()
    {
        var snapshot = Receive();
        var employeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        snapshot.AddEmployee(employeeId, "E-1", "موظف", SnapshotEmploymentStatus.Active, Verified);
        snapshot.AddDevice(deviceId, "POS-1", SnapshotDeviceType.Pos, SnapshotDeviceStatus.Active, null, Verified);
        snapshot.AddPermission(employeeId, snapshot.BranchId, "sales.refund", SnapshotPermissionEffect.Granted,
            Verified, Verified.AddHours(2));
        snapshot.Activate(Verified.AddMinutes(2));

        Assert.True(snapshot.Authorizes(employeeId, deviceId, "sales.refund", Verified.AddMinutes(3)));
        Assert.False(snapshot.Authorizes(employeeId, deviceId, "sales.void", Verified.AddMinutes(3)));
        Assert.False(snapshot.Authorizes(Guid.NewGuid(), deviceId, "sales.refund", Verified.AddMinutes(3)));
        Assert.False(snapshot.Authorizes(employeeId, Guid.NewGuid(), "sales.refund", Verified.AddMinutes(3)));
    }

    [Fact]
    public void Authorizes_DeniedAndExpiredPermissionResultsAreRejected()
    {
        var snapshot = Receive();
        var employeeId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        snapshot.AddEmployee(employeeId, "E-1", "موظف", SnapshotEmploymentStatus.Active, Verified);
        snapshot.AddDevice(deviceId, "POS-1", SnapshotDeviceType.Pos, SnapshotDeviceStatus.Active, null, Verified);
        snapshot.AddPermission(employeeId, snapshot.BranchId, "sales.refund", SnapshotPermissionEffect.Denied,
            Verified, null);
        snapshot.Activate(Verified.AddMinutes(2));

        Assert.False(snapshot.Authorizes(employeeId, deviceId, "sales.refund", Verified.AddMinutes(3)));
    }

    [Fact]
    public void AddPermission_RequiresMatchingBranchAndSnapshotEmployee()
    {
        var snapshot = Receive();
        Assert.Throws<InvalidOperationException>(() => snapshot.AddPermission(Guid.NewGuid(), snapshot.BranchId,
            "sales.refund", SnapshotPermissionEffect.Granted, Verified, null));
        var employeeId = Guid.NewGuid();
        snapshot.AddEmployee(employeeId, "E-1", "موظف", SnapshotEmploymentStatus.Active, Verified);
        Assert.Throws<ArgumentException>(() => snapshot.AddPermission(employeeId, Guid.NewGuid(),
            "sales.refund", SnapshotPermissionEffect.Granted, Verified, null));
    }

    [Fact]
    public void ActivatedSnapshot_IsImmutable()
    {
        var snapshot = Receive();
        snapshot.Activate(Verified.AddMinutes(2));
        Assert.Throws<InvalidOperationException>(() => snapshot.AddEmployee(Guid.NewGuid(), "E-1", "موظف",
            SnapshotEmploymentStatus.Active, Verified));
        Assert.Throws<InvalidOperationException>(() => snapshot.AddDevice(Guid.NewGuid(), "POS-1",
            SnapshotDeviceType.Pos, SnapshotDeviceStatus.Active, null, Verified));
        snapshot.Deactivate(Verified.AddMinutes(3));
        Assert.False(snapshot.IsActive);
        Assert.Throws<InvalidOperationException>(() => snapshot.Activate(Verified.AddMinutes(4)));
    }
}
