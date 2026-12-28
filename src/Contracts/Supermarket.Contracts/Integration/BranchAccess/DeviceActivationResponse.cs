namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>The activated device with its own credential, which is shown only here.</summary>
public sealed record DeviceActivationResponse(Guid DeviceId, string DeviceCode, string Credential)
{
    // Records print every property; a credential must never reach a log.
    public override string ToString() => nameof(DeviceActivationResponse);
}
