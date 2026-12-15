using Central.Domain.Organization;
using Xunit;

namespace Central.Domain.UnitTests.Organization;

/// <summary>
/// اختبارات نشر نسخة سياسة JSON مركزية وثباتها بعد النشر وإيقاف النسخة الفعالة.
/// </summary>
public sealed class RuntimePolicyTests
{
    [Fact]
    public void PublishedPolicy_IsVersionedAndCanOnlyBeDeactivated()
    {
        var now = DateTime.UtcNow;
        var policy = RuntimePolicy.Publish("OfflineSession", 1, "{\"idleMinutes\":30}", now, now, Guid.NewGuid());
        Assert.True(policy.IsActive);
        policy.Deactivate();
        Assert.False(policy.IsActive);
        Assert.Throws<InvalidOperationException>(policy.Deactivate);
    }
    [Fact]
    public void PolicyPayloadMustBeJsonObject()
    {
        var now = DateTime.UtcNow;
        Assert.Throws<ArgumentException>(() => RuntimePolicy.Publish("OfflineSession", 1, "[]", now, now, Guid.NewGuid()));
    }
}
