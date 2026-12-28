namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>
/// The current access of the branch. The payload is empty when the branch already has this version, and then only
/// the verification times are new.
/// </summary>
public sealed record BranchAccessSnapshotResponse(
    long Version, string PayloadHash, DateTime VerifiedAtUtc, DateTime ValidUntilUtc, byte[]? Payload);
