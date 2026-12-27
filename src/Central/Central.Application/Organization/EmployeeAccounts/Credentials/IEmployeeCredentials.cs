using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.EmployeeAccounts.Credentials;

/// <summary>
/// Employee sign-in credentials, kept by the identity store. Changes are staged only; the use case commits them,
/// including the failed attempt counter after a rejected password.
/// </summary>
public interface IEmployeeCredentials
{
    /// <summary>The account whose password matches, or null. The reason for a rejection is logged, not returned.</summary>
    Task<Guid?> VerifyAsync(string userName, string password);

    Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);

    Task<bool> AnyAccountExistsAsync(CancellationToken cancellationToken);

    Task<Result<Guid>> CreateAsync(string userName, string password);

    void AssignRole(Guid userId, Guid roleId);
}
