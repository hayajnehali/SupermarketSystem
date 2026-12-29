using Branch.Domain.Synchronization.SyncRejections;

namespace Branch.Application.Synchronization.SyncRejections.Repositories;

/// <summary>Persistence contract for the SyncRejection aggregate root.</summary>
public interface ISyncRejectionRepository
{
    /// <summary>The rejections of one stream among these records, by record.</summary>
    Task<IReadOnlyDictionary<Guid, SyncRejection>> GetByRecordIdsAsync(
        string streamName, IReadOnlyCollection<Guid> recordIds, CancellationToken cancellationToken);
    void Add(SyncRejection rejection);
}
