using Branch.Application.Synchronization.SyncRejections.Repositories;
using Branch.Domain.Synchronization.SyncRejections;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Synchronization.SyncRejections.Repositories;

/// <summary>
/// يحمّل رفض سجلات الصفحة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class SyncRejectionRepository(IBaseRepository<SyncRejection> repository) : ISyncRejectionRepository
{
    public async Task<IReadOnlyDictionary<Guid, SyncRejection>> GetByRecordIdsAsync(
        string streamName, IReadOnlyCollection<Guid> recordIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => x.StreamName == streamName && recordIds.Contains(x.RecordId))
            .ToDictionaryAsync(x => x.RecordId, cancellationToken);

    public void Add(SyncRejection rejection) => repository.Add(rejection);
}
