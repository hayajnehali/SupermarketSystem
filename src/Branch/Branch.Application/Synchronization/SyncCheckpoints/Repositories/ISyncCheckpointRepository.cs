using Branch.Domain.Synchronization.SyncCheckpoints;

namespace Branch.Application.Synchronization.SyncCheckpoints.Repositories;

/// <summary>Persistence contract for the SyncCheckpoint aggregate root.</summary>
public interface ISyncCheckpointRepository
{
    Task<SyncCheckpoint?> GetAsync(SyncDirection direction, string streamName, CancellationToken cancellationToken);
    void Add(SyncCheckpoint checkpoint);
}
