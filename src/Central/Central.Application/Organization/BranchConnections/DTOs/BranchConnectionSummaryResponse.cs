using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.BranchConnections.DTOs;

/// <summary>The connection state of one branch; a branch without a key has never been connected.</summary>
public sealed record BranchConnectionSummaryResponse(
    Guid BranchId, string BranchCode, LocalizedString BranchName, int ActiveKeyCount, DateTime? LastSeenAtUtc, long AccessVersion);
