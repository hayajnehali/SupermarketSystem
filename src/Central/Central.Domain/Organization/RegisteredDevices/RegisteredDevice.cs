using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
namespace Central.Domain.Organization.RegisteredDevices;

public enum RegisteredDeviceType : byte { Pos = 1, Printer = 2, Scale = 3, NetworkDevice = 4, Other = 5 }
public enum RegisteredDeviceStatus : byte { Pending = 1, Active = 2, Suspended = 3, Revoked = 4 }

/// <summary>
/// جذر الجهاز التشغيلي المسجل مركزياً لفرع واحد؛ يُفعَّل برمز يعمل مرة واحدة، ويحفظ بصمتي الرمز والاعتماد دون السر نفسه (TD-61).
/// </summary>
public sealed class RegisteredDevice : AggregateRoot
{
    private RegisteredDevice() { }
    public Guid BranchId { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public RegisteredDeviceType DeviceType { get; private set; }
    public string? ActivationCodeHash { get; private set; }
    public DateTime? ActivationCodeExpiresAtUtc { get; private set; }
    public string? CredentialThumbprint { get; private set; }
    public RegisteredDeviceStatus Status { get; private set; } = RegisteredDeviceStatus.Pending;
    public DateTime? ActivatedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public Guid? RevokedByUserId { get; private set; }

    public static RegisteredDevice Register(Guid branchId, string deviceCode, string displayName, RegisteredDeviceType type)
    {
        if (branchId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Branch identity cannot be empty.", nameof(branchId));
        EnsureRequiredText(deviceCode, 50, nameof(deviceCode)); EnsureRequiredText(displayName, 120, nameof(displayName));
        if (deviceCode != deviceCode.Trim())
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Device code cannot contain leading or trailing whitespace.", nameof(deviceCode));
        if (!Enum.IsDefined(type)) throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "Unknown device type.", nameof(type));
        return new RegisteredDevice { BranchId = branchId, DeviceCode = deviceCode, DisplayName = displayName, DeviceType = type };
    }

    /// <summary>
    /// Replaces any earlier code. An active device keeps its credential until the new code is used, so a lost
    /// credential can be replaced without registering the device again.
    /// </summary>
    public void IssueActivationCode(string codeHash, DateTime expiresAtUtc)
    {
        if (Status is not (RegisteredDeviceStatus.Pending or RegisteredDeviceStatus.Active))
            throw new RuleViolationException("RegisteredDevice.NotUsable", "A suspended or revoked device cannot be activated.");
        EnsureUtc(expiresAtUtc, nameof(expiresAtUtc));
        ActivationCodeHash = codeHash; ActivationCodeExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>Uses the code once and gives the device its credential.</summary>
    public void Activate(string codeHash, string credentialThumbprint, DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        if (Status is not (RegisteredDeviceStatus.Pending or RegisteredDeviceStatus.Active)
            || ActivationCodeHash is null || ActivationCodeHash != codeHash || atUtc >= ActivationCodeExpiresAtUtc)
            throw new RuleViolationException("RegisteredDevice.InvalidActivationCode", "The activation code is wrong, used or expired.");
        CredentialThumbprint = credentialThumbprint; Status = RegisteredDeviceStatus.Active; ActivatedAtUtc = atUtc;
        ClearActivationCode();
    }

    public void Suspend()
    {
        if (Status != RegisteredDeviceStatus.Active) throw new RuleViolationException("RegisteredDevice.NotActive", "Only an active device can be suspended.");
        Status = RegisteredDeviceStatus.Suspended;
        ClearActivationCode();
    }

    public void Reactivate()
    {
        if (Status != RegisteredDeviceStatus.Suspended) throw new RuleViolationException("RegisteredDevice.NotSuspended", "Only a suspended device can be reactivated.");
        Status = RegisteredDeviceStatus.Active;
    }

    /// <summary>Ends the use of the device for good; its credential never works again.</summary>
    public void Revoke(Guid actorUserId, DateTime atUtc)
    {
        if (Status == RegisteredDeviceStatus.Revoked) throw new RuleViolationException("RegisteredDevice.AlreadyRevoked", "The device is already revoked.");
        if (actorUserId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Revoking actor identity cannot be empty.", nameof(actorUserId));
        EnsureUtc(atUtc, nameof(atUtc));
        Status = RegisteredDeviceStatus.Revoked; RevokedAtUtc = atUtc; RevokedByUserId = actorUserId; CredentialThumbprint = null;
        ClearActivationCode();
    }

    private void ClearActivationCode() { ActivationCodeHash = null; ActivationCodeExpiresAtUtc = null; }
    private static void EnsureRequiredText(string value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidInputException(ValidationMessageKeys.Required, "The value is required.", name);
        if (value.Length > max) throw new InvalidInputException(ValidationMessageKeys.TooLong, $"The value cannot exceed {max} characters.", name, max);
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}
