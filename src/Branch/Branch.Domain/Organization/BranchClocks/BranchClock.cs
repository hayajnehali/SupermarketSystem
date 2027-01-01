using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Organization.BranchClocks;

/// <summary>
/// جذر آخر وقت شاهده خادم الفرع؛ يكشف إرجاع ساعة الجهاز إلى الخلف، ولا تمحوه إعادة التشغيل (TD-65).
/// </summary>
public sealed class BranchClock : AggregateRoot
{
    /// <summary>The difference that is still normal between two clocks (TD-61).</summary>
    public static readonly TimeSpan MaximumDifference = TimeSpan.FromMinutes(5);

    private BranchClock() { }
    public Guid BranchId { get; private set; }
    public DateTime LatestSeenAtUtc { get; private set; }

    public static BranchClock Create(Guid branchId, DateTime atUtc)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty.", nameof(branchId));
        EnsureUtc(atUtc);
        return new BranchClock { BranchId = branchId, LatestSeenAtUtc = atUtc };
    }

    /// <summary>Follows the clock forward. A clock that went back changes nothing, so the difference stays visible.</summary>
    public void RecordSeenTime(DateTime atUtc)
    {
        EnsureUtc(atUtc);
        if (atUtc > LatestSeenAtUtc) LatestSeenAtUtc = atUtc;
    }

    /// <summary>Central agreed with this time, so it is right even when it is earlier than the latest one.</summary>
    public void AcceptTimeConfirmedByCentral(DateTime atUtc)
    {
        EnsureUtc(atUtc);
        LatestSeenAtUtc = atUtc;
    }

    /// <summary>
    /// False when the clock went back, and also when nobody recorded the time lately, because then a change of the clock
    /// would stay unnoticed.
    /// </summary>
    public bool IsTrustedAt(DateTime atUtc)
    {
        EnsureUtc(atUtc);
        return (atUtc - LatestSeenAtUtc).Duration() <= MaximumDifference;
    }

    private static void EnsureUtc(DateTime value) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(value)); }
}
