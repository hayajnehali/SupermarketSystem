namespace Central.Application.Organization.RegisteredDevices.DTOs;

/// <summary>A new activation code. This is the only time that the code is shown.</summary>
public sealed record DeviceActivationCodeResponse(Guid DeviceId, string ActivationCode, DateTime ExpiresAtUtc)
{
    // Records print every property; a code must never reach a log.
    public override string ToString() => nameof(DeviceActivationCodeResponse);
}
