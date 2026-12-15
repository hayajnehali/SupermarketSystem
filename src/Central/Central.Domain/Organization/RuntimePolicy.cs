using System.Text.Json;
using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Organization;

/// <summary>
/// جذر نسخة سياسة التشغيل المركزية؛ يحتفظ بحمولة JSON منظمة وبنسخة فعالة واحدة لكل PolicyCode.
/// </summary>
public sealed class RuntimePolicy : AggregateRoot
{
    private RuntimePolicy() { }
    public string PolicyCode { get; private set; } = string.Empty;
    public long PolicyVersion { get; private set; }
    public string PolicyValue { get; private set; } = string.Empty;
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime PublishedAtUtc { get; private set; }
    public Guid PublishedByUserId { get; private set; }
    public bool IsActive { get; private set; }

    public static RuntimePolicy Publish(string policyCode, long version, string policyValue, DateTime effectiveFromUtc,
        DateTime publishedAtUtc, Guid publishedByUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policyCode); if (policyCode.Length > 100) throw new ArgumentOutOfRangeException(nameof(policyCode));
        if (version <= 0) throw new ArgumentOutOfRangeException(nameof(version));
        ArgumentException.ThrowIfNullOrWhiteSpace(policyValue);
        if (policyValue.Length > 100000) throw new ArgumentOutOfRangeException(nameof(policyValue));
        using (var document = JsonDocument.Parse(policyValue))
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("PolicyValue must be a JSON object.", nameof(policyValue));
        if (publishedByUserId == Guid.Empty) throw new ArgumentException("Publishing actor identity cannot be empty.", nameof(publishedByUserId));
        Utc(effectiveFromUtc, nameof(effectiveFromUtc)); Utc(publishedAtUtc, nameof(publishedAtUtc));
        if (publishedAtUtc < effectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(publishedAtUtc));
        return new RuntimePolicy { PolicyCode = policyCode, PolicyVersion = version, PolicyValue = policyValue,
            EffectiveFromUtc = effectiveFromUtc, PublishedAtUtc = publishedAtUtc, PublishedByUserId = publishedByUserId, IsActive = true };
    }
    public void Deactivate()
    {
        if (!IsActive) throw new InvalidOperationException("Runtime policy version is already inactive.");
        IsActive = false;
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
