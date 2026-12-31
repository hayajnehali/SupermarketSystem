using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Errors;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Application.Synchronization.SyncRejections.Services;
using Branch.Domain.Synchronization.SyncCheckpoints;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Synchronization.SyncCheckpoints.Services;

/// <summary>
/// يرسل إلى المركز صفحة من سجلات الفرع التي تغيّرت، ولا يتقدم إلا بعد أن يؤكد المركز حفظها (TD-05 وTD-63).
/// </summary>
/// <remarks>When the answer is lost, the same page is sent again. Central recognizes the records, so nothing happens twice.</remarks>
public sealed class BranchToCentralSync(
    IBranchAccessSnapshotRepository snapshots,
    ISyncCheckpointRepository checkpoints,
    SyncRejectionRecorder rejections,
    IBranchUnitOfWork unitOfWork)
{
    public async Task<Result<SyncPageResult>> CopyPageAsync<T>(
        string streamName,
        Func<long, CancellationToken, Task<BranchChangesPage<T>>> readFromBranch,
        Func<T, Guid> getRecordId,
        Func<UploadRequest<T>, CancellationToken, Task<Result<UploadResponse>>> sendToCentral,
        CancellationToken cancellationToken)
    {
        if (await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken) is not { } branchAccess)
            return Result<SyncPageResult>.Failure(SynchronizationErrors.AccessNotReceived);
        var checkpoint = await checkpoints.GetAsync(SyncDirection.BranchToCentral, streamName, cancellationToken);
        var branchPage = await readFromBranch(checkpoint?.LastAcknowledgedSequence ?? 0, cancellationToken);
        if (branchPage.Items.Count == 0)
            return Result<SyncPageResult>.Success(new SyncPageResult(0, false, []));

        var centralAnswer = await sendToCentral(new UploadRequest<T>(branchPage.Items), cancellationToken);
        if (!centralAnswer.IsSuccess)
            return Result<SyncPageResult>.Failure(centralAnswer.Errors);

        var refusedByCentral = centralAnswer.Data.Refused.Select(x => new RejectedRecord(x.RecordId, x.Reason)).ToArray();
        await rejections.UpdateRejectionsAsync(streamName, [.. branchPage.Items.Select(getRecordId)], refusedByCentral, cancellationToken);
        if (checkpoint is null)
            checkpoints.Add(checkpoint = SyncCheckpoint.Start(branchAccess.BranchId, SyncDirection.BranchToCentral, streamName));
        checkpoint.MoveTo(branchPage.Sequence);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<SyncPageResult>.Success(new SyncPageResult(branchPage.Items.Count - refusedByCentral.Length, branchPage.HasMore, refusedByCentral));
    }
}
