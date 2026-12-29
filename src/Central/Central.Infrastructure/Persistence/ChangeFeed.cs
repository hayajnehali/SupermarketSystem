using Microsoft.EntityFrameworkCore;
using Supermarket.Domain.Shared.Entities;

namespace Central.Infrastructure.Persistence;

/// <summary>One changed row and the aggregate that owns it.</summary>
internal sealed class ChangedRow
{
    public Guid AggregateId { get; init; }
    public long Sequence { get; init; }
}

/// <summary>The aggregates of one page, without repetition.</summary>
internal sealed record ChangedPage(IReadOnlyList<Guid> AggregateIds, long Sequence, bool HasMore);

/// <summary>
/// يجد ما تغيّر بعد رقم معروف، مرتباً برقم التغيير، دون جداول إضافية (TD-61).
/// </summary>
internal static class ChangeFeed
{
    public const int PageSize = 200;

    public static async Task<ChangedPage> ReadAsync<TRoot>(
        IQueryable<TRoot> roots, IQueryable<ChangedRow> changes, long known, CancellationToken cancellationToken)
        where TRoot : AggregateRoot
    {
        // A transaction that is still open can hold a lower number than one that is already saved. Reading stops
        // before the first open one, so the branch never passes a change that it has not seen.
        var committed = await roots.OrderBy(x => x.Id)
            .Select(x => RowVersions.ToNumber(RowVersions.LowestUncommitted()))
            .FirstOrDefaultAsync(cancellationToken) - 1;
        // The branch can only know more than Central after Central was restored from a backup; then it gets everything.
        var since = known > committed ? 0 : known;

        var rows = await changes
            .Where(x => x.Sequence > since && x.Sequence <= committed)
            .OrderBy(x => x.Sequence)
            .Take(PageSize)
            .ToListAsync(cancellationToken);
        return new ChangedPage(
            [.. rows.Select(x => x.AggregateId).Distinct()], rows.Count == 0 ? known : rows[^1].Sequence, rows.Count == PageSize);
    }
}
