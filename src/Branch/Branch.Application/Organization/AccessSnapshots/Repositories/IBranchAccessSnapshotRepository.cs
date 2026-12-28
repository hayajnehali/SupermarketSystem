using Branch.Domain.Organization.BranchAccessSnapshots;

namespace Branch.Application.Organization.AccessSnapshots.Repositories;

/// <summary>Persistence contract for the BranchAccessSnapshot aggregate root.</summary>
public interface IBranchAccessSnapshotRepository
{
    /// <summary>Loads the tracked active snapshot without its employees, permissions and devices.</summary>
    Task<BranchAccessSnapshot?> GetActiveAsync(CancellationToken cancellationToken);
    void Add(BranchAccessSnapshot snapshot);
}
