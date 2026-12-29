namespace Branch.Application.Organization.EmployeeSessions.Requests;

/// <summary>Input for opening a session at the branch; the device comes from its protected cookie, never from the request.</summary>
public sealed record SignInRequest(string UserName, string Password)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(SignInRequest);
}
