namespace Branch.Infrastructure.Organization.OfflineCredentials.Verification;

/// <summary>
/// مكان مفتاحَي الدخول دون إنترنت على جهاز الفرع؛ الاختيار صريح في الإعدادات، ولا ينتقل البرنامج من مكان إلى آخر وحده.
/// </summary>
public enum OfflineKeyStorage
{
    /// <summary>Windows keeps the keys, encrypted for the account that runs the program.</summary>
    Windows,

    /// <summary>The TPM of the computer keeps the keys. Stronger, and the decision about it is postponed (BRC-37).</summary>
    Tpm
}
