using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.OnlineStorePolicies;

/// <summary>
/// سياسة متجر إلكتروني مركزية قابلة للإصدار دون قواعد تنفيذية اعتباطية.
/// </summary>
public sealed class OnlineStorePolicy : AggregateRoot
{
    private OnlineStorePolicy() { }
    public string PolicyCode { get; private set; } = string.Empty;
    public string PolicyPayload { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    public static OnlineStorePolicy Publish(string code, string json, int version, DateTime from, DateTime? to)
    { EnsureRequiredText(code, 60, nameof(code)); ArgumentException.ThrowIfNullOrWhiteSpace(json); using var document = System.Text.Json.JsonDocument.Parse(json); if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object || json.Length > 8192) throw new ArgumentException("Policy must be a bounded JSON object.", nameof(json)); if (version <= 0) throw new ArgumentOutOfRangeException(nameof(version)); EnsureUtc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { PolicyCode = code, PolicyPayload = json, Version = version, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    public void Deactivate() { if (!IsActive) throw new InvalidOperationException("Policy is already inactive."); IsActive = false; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
