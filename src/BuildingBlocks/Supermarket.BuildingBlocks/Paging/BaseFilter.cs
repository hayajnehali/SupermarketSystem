using System.ComponentModel.DataAnnotations;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.BuildingBlocks.Paging;

/// <summary>
/// أساس كل Filter بحث؛ يحمل رقم الصفحة وحجمها فقط، بحدود تمنع قراءة نتائج غير مقيدة.
/// </summary>
public abstract class BaseFilter
{
    public const int MaxPageSize = 100;

    // The upper bound keeps the number of skipped rows within Int32 for every allowed page size.
    [Range(1, int.MaxValue / MaxPageSize, ErrorMessage = ValidationMessageKeys.OutOfRange)]
    public int PageNumber { get; init; } = 1;

    [Range(1, MaxPageSize, ErrorMessage = ValidationMessageKeys.OutOfRange)]
    public int PageSize { get; init; } = 20;
}
