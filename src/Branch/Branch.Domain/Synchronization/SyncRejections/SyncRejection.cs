using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Synchronization.SyncRejections;

/// <summary>
/// سجل وصل من المركز ورفضه الفرع لأنه غير سليم؛ يُعزل هنا مع سببه حتى يصل مصحّحاً، فلا يوقف بقية السجلات (TD-05).
/// </summary>
public sealed class SyncRejection : AggregateRoot
{
    public const int MaxReasonLength = 500;

    private SyncRejection() { }

    public string StreamName { get; private set; } = string.Empty;
    /// <summary>The identity of the record in Central.</summary>
    public Guid RecordId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTime RejectedAtUtc { get; private set; }
    /// <summary>When the corrected record arrived; empty while the record is still missing or outdated here.</summary>
    public DateTime? ResolvedAtUtc { get; private set; }

    public static SyncRejection Create(string streamName, Guid recordId, string reason, DateTime atUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(streamName);
        if (streamName.Length > 100) throw new ArgumentOutOfRangeException(nameof(streamName));
        var rejection = new SyncRejection { StreamName = streamName, RecordId = recordId };
        rejection.RejectAgain(reason, atUtc);
        return rejection;
    }

    public void RejectAgain(string reason, DateTime atUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); EnsureUtc(atUtc);
        Reason = reason.Length <= MaxReasonLength ? reason : reason[..MaxReasonLength];
        RejectedAtUtc = atUtc; ResolvedAtUtc = null;
    }

    public void Resolve(DateTime atUtc)
    {
        EnsureUtc(atUtc);
        ResolvedAtUtc ??= atUtc;
    }

    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
