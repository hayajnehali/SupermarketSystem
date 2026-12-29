using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Synchronization.SyncCheckpoints;

/// <summary>Who sends the data of a stream; the numbers are those of TD-10.</summary>
public enum SyncDirection : byte { CentralToBranch = 1, BranchToCentral = 2 }

/// <summary>
/// يحفظ إلى أين وصل الفرع في مسار مزامنة واحد؛ يتقدم في الحفظ نفسه مع بيانات الصفحة، فلا تضيع صفحة ولا تُعدّ محفوظة قبل حفظها (TD-10).
/// </summary>
public sealed class SyncCheckpoint : AggregateRoot
{
    private SyncCheckpoint() { }

    public Guid BranchId { get; private set; }
    public SyncDirection Direction { get; private set; }
    public string StreamName { get; private set; } = string.Empty;
    public long LastAcknowledgedSequence { get; private set; }

    public static SyncCheckpoint Start(Guid branchId, SyncDirection direction, string streamName)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty.", nameof(branchId));
        if (!Enum.IsDefined(direction)) throw new ArgumentOutOfRangeException(nameof(direction));
        ArgumentException.ThrowIfNullOrWhiteSpace(streamName);
        if (streamName.Length > 100) throw new ArgumentOutOfRangeException(nameof(streamName));
        return new() { BranchId = branchId, Direction = direction, StreamName = streamName };
    }

    /// <summary>The sequence can also go back: after Central is restored from a backup it sends everything again.</summary>
    public void MoveTo(long sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        LastAcknowledgedSequence = sequence;
    }
}
