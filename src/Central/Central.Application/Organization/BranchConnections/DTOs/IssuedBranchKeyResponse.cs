namespace Central.Application.Organization.BranchConnections.DTOs;

/// <summary>A new branch key. This is the only time that the key is shown.</summary>
public sealed record IssuedBranchKeyResponse(Guid KeyId, string Key)
{
    // Records print every property; a key must never reach a log.
    public override string ToString() => nameof(IssuedBranchKeyResponse);
}
