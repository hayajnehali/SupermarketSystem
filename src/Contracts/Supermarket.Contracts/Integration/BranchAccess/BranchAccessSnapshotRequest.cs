namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>What the branch already has; both values are empty before its first snapshot.</summary>
public sealed record BranchAccessSnapshotRequest(long? KnownVersion = null, string? KnownHash = null);
