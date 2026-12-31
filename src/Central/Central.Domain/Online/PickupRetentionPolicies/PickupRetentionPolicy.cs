using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Online.PickupRetentionPolicies;

/// <summary>
/// الإجراء المعتمد للبضاعة المتروكة بعد انتهاء مدة استلام الطلب.
/// </summary>
public enum PickupRetentionAction : byte { ReturnToStockAfterInspection = 1, Quarantine = 2, OtherApprovedDisposition = 3 }

/// <summary>
/// سياسة مركزية لمدة الاحتفاظ بطلب استلام قبل إنشاء قضية عدم التحصيل.
/// </summary>
public sealed class PickupRetentionPolicy : AggregateRoot
{
    private PickupRetentionPolicy() { }
    public int RetentionHours { get; private set; }
    public PickupRetentionAction Action { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsActive { get; private set; }
    public static PickupRetentionPolicy Create(int hours, PickupRetentionAction action, DateTime from, DateTime? to = null)
    { if (hours <= 0 || hours > 720) throw new ArgumentOutOfRangeException(nameof(hours)); if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action)); EnsureUtc(from); if (to.HasValue && (to.Value.Kind != DateTimeKind.Utc || to <= from)) throw new ArgumentOutOfRangeException(nameof(to)); return new() { RetentionHours = hours, Action = action, EffectiveFromUtc = from, EffectiveToUtc = to, IsActive = true }; }
    public void Deactivate() { if (!IsActive) throw new InvalidOperationException("Policy is inactive."); IsActive = false; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
