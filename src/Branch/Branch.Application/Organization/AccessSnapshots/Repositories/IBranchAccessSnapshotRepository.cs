using Branch.Domain.Organization.BranchAccessSnapshots;

namespace Branch.Application.Organization.AccessSnapshots.Repositories;

/// <summary>Persistence contract for the BranchAccessSnapshot aggregate root.</summary>
public interface IBranchAccessSnapshotRepository
{
    /// <summary>Loads the tracked active snapshot with the named parts.</summary>
    Task<BranchAccessSnapshot?> GetActiveAsync(BranchAccessParts parts, CancellationToken cancellationToken);

    /// <summary>The active device that holds this credential, from the active snapshot.</summary>
    Task<Guid?> FindActiveDeviceAsync(string credentialThumbprint, CancellationToken cancellationToken);
    void Add(BranchAccessSnapshot snapshot);
}
