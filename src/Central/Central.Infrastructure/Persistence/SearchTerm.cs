namespace Central.Infrastructure.Persistence;

/// <summary>
/// يوحّد نص البحث في استعلامات المركز: النص الفارغ يعني عدم التصفية، وغيره تُزال فراغاته الطرفية.
/// </summary>
internal static class SearchTerm
{
    public static string? Normalize(string? search) => string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
