namespace Central.Application.Organization.BranchConnections.Models;

/// <summary>The active branch that a valid key belongs to.</summary>
public sealed record VerifiedBranchKey(Guid BranchConnectionId, Guid BranchId);
