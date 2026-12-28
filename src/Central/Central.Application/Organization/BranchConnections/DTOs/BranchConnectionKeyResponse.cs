namespace Central.Application.Organization.BranchConnections.DTOs;

/// <summary>A branch key without its secret.</summary>
public sealed record BranchConnectionKeyResponse(
    Guid Id, DateTime IssuedAtUtc, Guid? IssuedByUserId, DateTime? RevokedAtUtc, Guid? RevokedByUserId);
