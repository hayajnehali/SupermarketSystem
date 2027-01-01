using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.BranchClocks.Repositories;
using Branch.Domain.Organization.BranchClocks;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Organization.BranchClocks.Services;

/// <summary>
/// يسجّل كل دقيقة آخر وقت شاهده خادم الفرع، حتى ينكشف إرجاع الساعة إلى الخلف (TD-65).
/// </summary>
public sealed class BranchClockService(
    IBranchClockRepository clocks, IBranchAccessSnapshotRepository snapshots, IBranchUnitOfWork unitOfWork, IClock clock)
{
    /// <summary>Does nothing before the first access snapshot, because the server does not know its branch yet.</summary>
    public async Task RecordSeenTimeAsync(CancellationToken cancellationToken = default)
    {
        if (await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken) is not { } access)
            return;
        var now = clock.UtcNow.UtcDateTime;
        if (await clocks.GetAsync(access.BranchId, cancellationToken) is { } known)
            known.RecordSeenTime(now);
        else
            clocks.Add(BranchClock.Create(access.BranchId, now));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Stages the time that Central agreed with; the caller saves it together with the answer of Central.</summary>
    public async Task StageTimeConfirmedByCentralAsync(Guid branchId, DateTime atUtc, CancellationToken cancellationToken)
    {
        if (await clocks.GetAsync(branchId, cancellationToken) is { } known)
            known.AcceptTimeConfirmedByCentral(atUtc);
        else
            clocks.Add(BranchClock.Create(branchId, atUtc));
    }
}
