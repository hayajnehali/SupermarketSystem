using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Errors;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Application.Synchronization.SyncRejections.Repositories;
using Branch.Domain.Synchronization.SyncCheckpoints;
using Branch.Domain.Synchronization.SyncRejections;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Synchronization.SyncCheckpoints.Services;

/// <summary>
/// يستلم صفحة تغييرات من أي مسار: يسأل عمّا بعد آخر رقم محفوظ، ثم يحفظ السجلات والرقم الجديد معاً، ويعزل السجل غير السليم وحده (TD-05 وTD-61).
/// </summary>
public sealed class ChangeReceiver(
    IBranchAccessSnapshotRepository snapshots,
    ISyncCheckpointRepository checkpoints,
    ISyncRejectionRepository rejections,
    IBranchUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<ReceivedChanges>> ReceiveAsync<TItem, TRoot>(
        ChangeStream<TItem, TRoot> stream, CancellationToken cancellationToken)
        where TRoot : class
    {
        if (await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken) is not { } access)
            return Result<ReceivedChanges>.Failure(SynchronizationErrors.AccessNotReceived);
        var checkpoint = await checkpoints.GetAsync(SyncDirection.CentralToBranch, stream.Name, cancellationToken);

        var answer = await stream.Request(new ChangesRequest(checkpoint?.LastAcknowledgedSequence ?? 0), cancellationToken);
        if (!answer.IsSuccess)
            return Result<ReceivedChanges>.Failure(answer.Errors);
        var page = answer.Data;
        if (page.BranchId != access.BranchId)
            throw new InvalidOperationException("The branch key belongs to another branch than the data of this server.");
        if (page.Items.Count == 0)
            return Result<ReceivedChanges>.Success(new ReceivedChanges(0, false, []));

        var rejected = await StageAsync(stream, page.Items, cancellationToken);
        if (checkpoint is null)
            checkpoints.Add(checkpoint = SyncCheckpoint.Start(access.BranchId, SyncDirection.CentralToBranch, stream.Name));
        checkpoint.MoveTo(page.Sequence);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ReceivedChanges>.Success(new ReceivedChanges(page.Items.Count - rejected.Count, page.HasMore, rejected));
    }

    private async Task<List<RejectedRecord>> StageAsync<TItem, TRoot>(
        ChangeStream<TItem, TRoot> stream, IReadOnlyList<TItem> items, CancellationToken cancellationToken)
        where TRoot : class
    {
        Guid[] ids = [.. items.Select(stream.RecordId)];
        var known = await stream.Load(ids, cancellationToken);
        var earlier = await rejections.GetByRecordIdsAsync(stream.Name, ids, cancellationToken);
        var now = clock.UtcNow.UtcDateTime;
        var rejected = new List<RejectedRecord>();
        foreach (var item in items)
        {
            var id = stream.RecordId(item);
            var rejection = earlier.GetValueOrDefault(id);
            try
            {
                if (known.TryGetValue(id, out var root))
                    stream.Update(root, item);
                else
                    stream.Add(stream.Create(item));
                rejection?.Resolve(now);
            }
            // Domain refuses invalid content with an argument exception, before it changes anything. The record is sent
            // again when it is corrected in Central, so the stream can pass it. Any other exception is a defect.
            catch (ArgumentException exception)
            {
                rejected.Add(new RejectedRecord(id, exception.Message));
                if (rejection is null)
                    rejections.Add(SyncRejection.Create(stream.Name, id, exception.Message, now));
                else
                    rejection.RejectAgain(exception.Message, now);
            }
        }

        return rejected;
    }
}
