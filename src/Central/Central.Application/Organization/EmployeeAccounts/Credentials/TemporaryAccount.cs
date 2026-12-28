namespace Central.Application.Organization.EmployeeAccounts.Credentials;

/// <summary>A new account with the password that its employee must replace.</summary>
public sealed record TemporaryAccount(Guid UserId, string Password)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(TemporaryAccount);
}
