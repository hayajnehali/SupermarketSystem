namespace Supermarket.BuildingBlocks.Time;

/// <summary>
/// يوفّر تطبيق الساعة الفعلية للنظام ويعيد الوقت الحالي بتوقيت UTC عبر IClock.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}