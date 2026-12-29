namespace Branch.Infrastructure.CentralConnection;

/// <summary>
/// عنوان المركز ومفتاح الفرع؛ المفتاح سر يُحفظ في User Secrets أو مخزن أسرار الخادم، ولا يُكتب في appsettings.
/// </summary>
public sealed class CentralConnectionOptions
{
    public const string Section = "CentralConnection";

    public Uri? BaseAddress { get; set; }
    public string? BranchKey { get; set; }

    /// <summary>How long the branch waits for one answer.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>The key travels with every request, so only a connection on this machine may do without TLS.</summary>
    public bool HasSafeAddress
        => BaseAddress is { IsAbsoluteUri: true } address && (address.Scheme == Uri.UriSchemeHttps || address.IsLoopback);
}
