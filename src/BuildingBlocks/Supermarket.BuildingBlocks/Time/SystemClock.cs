namespace Supermarket.BuildingBlocks.Time;

/// <summary>Production clock backed by the system UTC clock.</summary>
/// <summary>
/// يوفر الوقت الحالي بتوقيت UTC باستخدام ساعة النظام، ويُستخدم كتطبيق الإنتاج لواجهة IClock.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}