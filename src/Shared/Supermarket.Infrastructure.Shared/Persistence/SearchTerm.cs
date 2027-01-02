namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يوحّد نص البحث برقم أو رمز: النص الفارغ يعني عدم التصفية، وغيره تُزال فراغاته الطرفية.
/// </summary>
public static class SearchTerm
{
    public static string? Normalize(string? search) => string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
