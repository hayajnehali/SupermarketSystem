using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Errors;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Application.Synchronization.SyncRejections.Services;
using Branch.Domain.Synchronization.SyncCheckpoints;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Synchronization.SyncCheckpoints.Services;

/// <summary>
/// ينسخ صفحة تغييرات من المركز إلى الفرع: يسأل عمّا بعد آخر رقم محفوظ، ثم يحفظ السجلات والرقم الجديد معاً، ويعزل السجل غير السليم وحده (TD-05 وTD-61).
/// </summary>
public sealed class CentralToBranchSync(
    IBranchAccessSnapshotRepository snapshots,
    ISyncCheckpointRepository checkpoints,
    SyncRejectionRecorder rejections,
    IBranchUnitOfWork unitOfWork)
{
    public async Task<Result<SyncPageResult>> CopyPageAsync<TCentral, TBranch>(
        CentralToBranchInstructions<TCentral, TBranch> instructions, CancellationToken cancellationToken)
        where TBranch : class
    {
        if (await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken) is not { } branchAccess)
            return Result<SyncPageResult>.Failure(SynchronizationErrors.AccessNotReceived);
        var checkpoint = await checkpoints.GetAsync(SyncDirection.CentralToBranch, instructions.StreamName, cancellationToken);

        var centralAnswer = await instructions.AskCentral(new ChangesRequest(checkpoint?.LastAcknowledgedSequence ?? 0), cancellationToken);
        if (!centralAnswer.IsSuccess)
            return Result<SyncPageResult>.Failure(centralAnswer.Errors);
        var centralPage = centralAnswer.Data;
        if (centralPage.BranchId != branchAccess.BranchId)
            throw new InvalidOperationException("The branch key belongs to another branch than the data of this server.");
        if (centralPage.Items.Count == 0)
            return Result<SyncPageResult>.Success(new SyncPageResult(0, false, []));

        var rejected = await ApplyToBranchAsync(instructions, centralPage.Items, cancellationToken);
        if (checkpoint is null)
            checkpoints.Add(checkpoint = SyncCheckpoint.Start(branchAccess.BranchId, SyncDirection.CentralToBranch, instructions.StreamName));
        checkpoint.MoveTo(centralPage.Sequence);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<SyncPageResult>.Success(new SyncPageResult(centralPage.Items.Count - rejected.Count, centralPage.HasMore, rejected));
    }

    private async Task<List<RejectedRecord>> ApplyToBranchAsync<TCentral, TBranch>(
        CentralToBranchInstructions<TCentral, TBranch> instructions, IReadOnlyList<TCentral> centralRecords, CancellationToken cancellationToken)
        where TBranch : class
    {
        Guid[] ids = [.. centralRecords.Select(instructions.GetRecordId)];
        var alreadyInBranch = await instructions.FindInBranch(ids, cancellationToken);
        var rejected = new List<RejectedRecord>();
        foreach (var fromCentral in centralRecords)
        {
            var id = instructions.GetRecordId(fromCentral);
            try
            {
                if (alreadyInBranch.TryGetValue(id, out var inBranch))
                    instructions.UpdateInBranch(inBranch, fromCentral);
                else
                    instructions.AddToBranch(instructions.CreateForBranch(fromCentral));
            }
            // Domain refuses invalid content with an argument exception, before it changes anything. The record is sent
            // again when it is corrected in Central, so the stream can pass it. Any other exception is a defect.
            catch (ArgumentException exception)
            {
                rejected.Add(new RejectedRecord(id, exception.Message));
            }
        }

        await rejections.UpdateRejectionsAsync(instructions.StreamName, ids, rejected, cancellationToken);
        return rejected;
    }
}
