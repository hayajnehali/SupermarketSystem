namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>The single-use code that was entered on the device.</summary>
public sealed record DeviceActivationRequest(string ActivationCode)
{
    // Records print every property; a code must never reach a log.
    public override string ToString() => nameof(DeviceActivationRequest);
}
