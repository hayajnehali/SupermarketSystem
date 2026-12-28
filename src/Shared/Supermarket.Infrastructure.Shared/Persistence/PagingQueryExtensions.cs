using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// ينفّذ الاستعلام المرتب كصفحة محدودة مع العدد الكلي، دون إخراج IQueryable من Infrastructure.
/// </summary>
public static class PagingQueryExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> orderedQuery, BaseFilter filter, CancellationToken cancellationToken)
    {
        var skipped = (filter.PageNumber - 1) * filter.PageSize;
        var items = await orderedQuery
            .Skip(skipped)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        // A page that is not full is the last one, so its own rows already give the total.
        var isLastPage = items.Count < filter.PageSize && (items.Count > 0 || skipped == 0);
        var totalCount = isLastPage ? skipped + items.Count : await orderedQuery.CountAsync(cancellationToken);
        return new PagedResult<T>(items, filter.PageNumber, filter.PageSize, totalCount);
    }
}
