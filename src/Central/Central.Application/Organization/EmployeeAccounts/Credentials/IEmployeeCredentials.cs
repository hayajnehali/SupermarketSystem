using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.EmployeeAccounts.Credentials;

/// <summary>
/// Employee sign-in credentials, kept by the identity store. Changes are staged only; the use case commits them,
/// including the failed attempt counter after a rejected password.
/// </summary>
public interface IEmployeeCredentials
{
    /// <summary>The account whose password matches, or null. The reason for a rejection is logged, not returned.</summary>
    Task<Guid?> VerifyPasswordAsync(string userName, string password);

    Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);

    Task<bool> AnyAccountExistsAsync(CancellationToken cancellationToken);

    Task<Result<Guid>> CreateAccountAsync(string userName, string password);

    /// <summary>Creates an account with a generated password that must be replaced at the first sign-in.</summary>
    Task<Result<TemporaryAccount>> CreateAccountWithTemporaryPasswordAsync(string userName);

    /// <summary>Replaces the password with a generated one, ends a temporary lock and returns the new password.</summary>
    Task<string> ResetPasswordAsync(Guid userId);

    void AssignRole(Guid userId, Guid roleId);

    /// <summary>Replaces the one core role of the account.</summary>
    Task ChangeRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken);
}
