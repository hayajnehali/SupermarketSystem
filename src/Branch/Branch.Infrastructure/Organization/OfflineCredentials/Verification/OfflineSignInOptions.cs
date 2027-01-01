namespace Branch.Infrastructure.Organization.OfflineCredentials.Verification;

/// <summary>
/// إعداد الدخول دون إنترنت؛ مفعّل، ويحفظ Windows مفتاحيه إلى أن يُحسم قرار شريحة TPM (TD-65). لا يحوي أي سر.
/// </summary>
public sealed class OfflineSignInOptions
{
    public const string Section = "OfflineSignIn";

    public bool Enabled { get; set; } = true;

    public OfflineKeyStorage KeyStorage { get; set; } = OfflineKeyStorage.Windows;

    /// <summary>The name of the keys on this computer. The keys themselves are not a setting.</summary>
    public string KeyName { get; set; } = "Supermarket.Branch.OfflineSignIn";
}
