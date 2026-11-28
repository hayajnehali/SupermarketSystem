namespace Supermarket.BuildingBlocks.Time;

/// <summary>Production clock backed by the system UTC clock.</summary>
/// <summary>
/// يوفّر تطبيق الساعة الفعلية للنظام ويعيد الوقت الحالي بتوقيت UTC عبر IClock.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}