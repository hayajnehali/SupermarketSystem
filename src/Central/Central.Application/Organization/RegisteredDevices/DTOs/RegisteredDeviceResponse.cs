using Central.Domain.Organization.RegisteredDevices;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.RegisteredDevices.DTOs;

/// <summary>A device of a branch, without its secrets.</summary>
public sealed record RegisteredDeviceResponse(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    LocalizedString BranchName,
    string DeviceCode,
    string DisplayName,
    RegisteredDeviceType DeviceType,
    RegisteredDeviceStatus Status,
    DateTime? ActivationCodeExpiresAtUtc,
    DateTime? ActivatedAtUtc,
    DateTime? RevokedAtUtc,
    Guid? RevokedByUserId);
