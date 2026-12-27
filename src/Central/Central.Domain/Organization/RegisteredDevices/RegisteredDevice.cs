using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Organization.RegisteredDevices;

public enum RegisteredDeviceType : byte { Pos = 1, Printer = 2, Scale = 3, NetworkDevice = 4, Other = 5 }
public enum RegisteredDeviceStatus : byte { Pending = 1, Active = 2, Suspended = 3, Revoked = 4 }

/// <summary>
/// جذر الجهاز التشغيلي المسجل مركزياً؛ يحتفظ بمرجع اعتماد محمي وبصمة اختيارية دون تخزين سر الجهاز نفسه.
/// </summary>
public sealed class RegisteredDevice : AggregateRoot
{
    private RegisteredDevice() { }
    public Guid BranchId { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public RegisteredDeviceType DeviceType { get; private set; }
    public string CredentialReference { get; private set; } = string.Empty;
    public string? CredentialThumbprint { get; private set; }
    public RegisteredDeviceStatus Status { get; private set; } = RegisteredDeviceStatus.Pending;
    public DateTime RegisteredAtUtc { get; private set; }
    public DateTime? LastSeenAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedByUserId { get; private set; }

    public static RegisteredDevice Register(Guid branchId, string deviceCode, string displayName, RegisteredDeviceType type,
        string credentialReference, string? credentialThumbprint, DateTime registeredAtUtc)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty.", nameof(branchId));
        Required(deviceCode, 50, nameof(deviceCode)); Required(displayName, 120, nameof(displayName));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        Required(credentialReference, 200, nameof(credentialReference));
        if (credentialThumbprint?.Length > 128) throw new ArgumentOutOfRangeException(nameof(credentialThumbprint));
        Utc(registeredAtUtc, nameof(registeredAtUtc));
        return new RegisteredDevice { BranchId = branchId, DeviceCode = deviceCode, DisplayName = displayName,
            DeviceType = type, CredentialReference = credentialReference, CredentialThumbprint = credentialThumbprint,
            RegisteredAtUtc = registeredAtUtc };
    }
    public void Activate()
    {
        if (Status != RegisteredDeviceStatus.Pending) throw new InvalidOperationException("Only a pending device can be activated.");
        Status = RegisteredDeviceStatus.Active;
    }
    public void Suspend()
    {
        if (Status != RegisteredDeviceStatus.Active) throw new InvalidOperationException("Only an active device can be suspended.");
        Status = RegisteredDeviceStatus.Suspended;
    }
    public void Reactivate()
    {
        if (Status != RegisteredDeviceStatus.Suspended) throw new InvalidOperationException("Only a suspended device can be reactivated.");
        Status = RegisteredDeviceStatus.Active;
    }
    public void RotateCredential(string credentialReference, string? credentialThumbprint)
    {
        if (Status is RegisteredDeviceStatus.Revoked) throw new InvalidOperationException("A revoked device cannot rotate credentials.");
        Required(credentialReference, 200, nameof(credentialReference));
        if (credentialThumbprint?.Length > 128) throw new ArgumentOutOfRangeException(nameof(credentialThumbprint));
        CredentialReference = credentialReference; CredentialThumbprint = credentialThumbprint;
    }
    public void RecordSuccessfulActivity(DateTime atUtc)
    {
        if (Status != RegisteredDeviceStatus.Active) throw new InvalidOperationException("Only an active device can report authenticated activity.");
        Utc(atUtc, nameof(atUtc));
        if (atUtc < RegisteredAtUtc || (LastSeenAtUtc.HasValue && atUtc < LastSeenAtUtc.Value))
            throw new ArgumentOutOfRangeException(nameof(atUtc));
        LastSeenAtUtc = atUtc;
    }
    public void Revoke(Guid actorUserId, DateTime atUtc)
    {
        if (Status == RegisteredDeviceStatus.Revoked) throw new InvalidOperationException("Device is already revoked.");
        if (actorUserId == Guid.Empty) throw new ArgumentException("Revoking actor identity cannot be empty.", nameof(actorUserId));
        Utc(atUtc, nameof(atUtc));
        if (atUtc < RegisteredAtUtc || (LastSeenAtUtc.HasValue && atUtc < LastSeenAtUtc.Value)) throw new ArgumentOutOfRangeException(nameof(atUtc));
        Status = RegisteredDeviceStatus.Revoked; RevokedAtUtc = atUtc; RevokedByUserId = actorUserId;
    }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
