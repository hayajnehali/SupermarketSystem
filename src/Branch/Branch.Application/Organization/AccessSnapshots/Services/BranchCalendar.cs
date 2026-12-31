using Branch.Application.Organization.AccessSnapshots.Repositories;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Organization.AccessSnapshots.Services;

/// <summary>
/// يعطي تاريخ اليوم في الفرع حسب منطقته الزمنية التي حددها المركز؛ تُحسب به الصلاحية لا بتاريخ UTC.
/// </summary>
public sealed class BranchCalendar(IBranchAccessSnapshotRepository snapshots, IClock clock)
{
    public async Task<DateOnly> GetBranchDateAsync(CancellationToken cancellationToken)
        => await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken) is { } access
            ? access.LocalDateAt(clock.UtcNow.UtcDateTime)
            : throw new InvalidOperationException("The branch has no active access snapshot, so its time zone is unknown.");
}
