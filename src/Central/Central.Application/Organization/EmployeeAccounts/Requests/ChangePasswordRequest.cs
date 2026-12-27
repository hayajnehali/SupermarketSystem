namespace Central.Application.Organization.EmployeeAccounts.Requests;

/// <summary>Input for replacing the signed-in employee's own password.</summary>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(ChangePasswordRequest);
}
