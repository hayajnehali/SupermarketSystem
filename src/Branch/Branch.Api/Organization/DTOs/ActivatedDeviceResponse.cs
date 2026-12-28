namespace Branch.Api.Organization.DTOs;

/// <summary>The device that was activated. Its credential is only in the protected cookie.</summary>
public sealed record ActivatedDeviceResponse(Guid DeviceId, string DeviceCode);
