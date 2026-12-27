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
        var totalCount = await orderedQuery.CountAsync(cancellationToken);
        var items = await orderedQuery
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, filter.PageNumber, filter.PageSize, totalCount);
    }
}
