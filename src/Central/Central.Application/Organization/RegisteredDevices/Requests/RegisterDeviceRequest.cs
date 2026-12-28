using Central.Domain.Organization.RegisteredDevices;

namespace Central.Application.Organization.RegisteredDevices.Requests;

/// <summary>Input for a new device of one branch.</summary>
public sealed record RegisterDeviceRequest(
    Guid BranchId, string DeviceCode, string DisplayName, RegisteredDeviceType DeviceType);
