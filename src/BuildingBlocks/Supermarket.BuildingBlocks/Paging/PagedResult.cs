namespace Supermarket.BuildingBlocks.Paging;

/// <summary>
/// نتيجة صفحة واحدة مع العدد الكلي للعناصر المطابقة.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount);
