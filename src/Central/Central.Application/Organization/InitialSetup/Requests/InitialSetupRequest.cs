namespace Central.Application.Organization.InitialSetup.Requests;

/// <summary>Input for the first central administrator.</summary>
public sealed record InitialSetupRequest(
    string EmployeeNumber,
    string FullName,
    string UserName,
    string Password)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(InitialSetupRequest);
}
