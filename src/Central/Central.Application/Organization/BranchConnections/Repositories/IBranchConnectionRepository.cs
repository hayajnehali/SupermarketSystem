using Central.Domain.Organization.BranchConnections;

namespace Central.Application.Organization.BranchConnections.Repositories;

/// <summary>Persistence contract for the BranchConnection aggregate root.</summary>
public interface IBranchConnectionRepository
{
    /// <summary>Loads the tracked connection of the branch without its keys.</summary>
    Task<BranchConnection?> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken);
    Task<BranchConnection?> GetWithKeysAsync(Guid branchId, CancellationToken cancellationToken);
    void Add(BranchConnection connection);
}
