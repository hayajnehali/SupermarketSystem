using Branch.Domain.Organization.OfflineCredentials;

namespace Branch.Application.Organization.OfflineCredentials.Repositories;

/// <summary>Persistence contract for the OfflineCredential aggregate root.</summary>
public interface IOfflineCredentialRepository
{
    Task<OfflineCredential?> GetByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken);

    /// <summary>The latest one, because a user name can move to another employee.</summary>
    Task<OfflineCredential?> GetLatestByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);
    void Add(OfflineCredential credential);
}
