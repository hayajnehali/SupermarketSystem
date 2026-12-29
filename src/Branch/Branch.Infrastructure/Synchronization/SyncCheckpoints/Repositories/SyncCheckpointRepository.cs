using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Domain.Synchronization.SyncCheckpoints;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Synchronization.SyncCheckpoints.Repositories;

/// <summary>
/// يحمّل نقطة الوصول في مسار واحد ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class SyncCheckpointRepository(IBaseRepository<SyncCheckpoint> repository) : ISyncCheckpointRepository
{
    public Task<SyncCheckpoint?> GetAsync(SyncDirection direction, string streamName, CancellationToken cancellationToken)
        => repository.Query().SingleOrDefaultAsync(x => x.Direction == direction && x.StreamName == streamName, cancellationToken);

    public void Add(SyncCheckpoint checkpoint) => repository.Add(checkpoint);
}
