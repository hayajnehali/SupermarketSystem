using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncRejections.Repositories;
using Branch.Domain.Synchronization.SyncRejections;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Synchronization.SyncRejections.Services;

/// <summary>
/// يسجّل سجلات الصفحة المرفوضة مع أسبابها، ويعلّم ما نجح منها كمحلول؛ يستخدمه الاستلام من المركز والإرسال إليه.
/// </summary>
public sealed class SyncRejectionRecorder(ISyncRejectionRepository rejections, IClock clock)
{
    /// <param name="streamName">The stream of the page.</param>
    /// <param name="recordIds">Every record of the page.</param>
    /// <param name="rejected">Those that were refused; all others succeeded.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    public async Task UpdateRejectionsAsync(string streamName, IReadOnlyCollection<Guid> recordIds,
        IReadOnlyCollection<RejectedRecord> rejected, CancellationToken cancellationToken)
    {
        var earlier = await rejections.GetByRecordIdsAsync(streamName, recordIds, cancellationToken);
        var now = clock.UtcNow.UtcDateTime;
        foreach (var record in rejected)
            if (earlier.TryGetValue(record.RecordId, out var known))
                known.RejectAgain(record.Reason, now);
            else
                rejections.Add(SyncRejection.Create(streamName, record.RecordId, record.Reason, now));
        foreach (var resolved in earlier.Values.Where(x => rejected.All(r => r.RecordId != x.RecordId)))
            resolved.Resolve(now);
    }
}
