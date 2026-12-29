namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يوحّد نص البحث في استعلامات المركز والفرع: النص الفارغ يعني عدم التصفية، وغيره تُزال فراغاته الطرفية.
/// </summary>
public static class SearchTerm
{
    public static string? Normalize(string? search) => string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
