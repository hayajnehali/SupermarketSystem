namespace Central.Application.Organization.EmployeeSessions.Requests;

/// <summary>Input for opening a session; without a branch, a central administrator works in none, and others get the first available one by code.</summary>
public sealed record SignInRequest(string UserName, string Password, Guid? BranchId = null)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(SignInRequest);
}
