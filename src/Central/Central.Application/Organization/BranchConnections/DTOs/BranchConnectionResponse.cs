namespace Central.Application.Organization.BranchConnections.DTOs;

/// <summary>The connection of one branch with all its keys, the newest first.</summary>
public sealed record BranchConnectionResponse(
    Guid BranchId, DateTime? LastSeenAtUtc, long AccessVersion, IReadOnlyList<BranchConnectionKeyResponse> Keys);
