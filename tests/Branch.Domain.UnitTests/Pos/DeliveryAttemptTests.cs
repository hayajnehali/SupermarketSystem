using Branch.Domain.Pos.Fulfillment;
using Xunit;

namespace Branch.Domain.UnitTests.Pos;

/// <summary>
/// اختبارات حد المحاولة الواحدة واشتراط سبب واضح عند فشل التوصيل.
/// </summary>
public sealed class DeliveryAttemptTests
{
    [Fact]
    public void DeliveryAttempt_RejectsRetryAndRequiresFailureReason()
    {
        var now = DateTime.UtcNow;
        Assert.Throws<ArgumentOutOfRangeException>(() => DeliveryAttempt.Record(Guid.NewGuid(), Guid.NewGuid(), 2,
            DeliveryAttemptStatus.Delivered, now, Guid.NewGuid(), null, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => DeliveryAttempt.Record(Guid.NewGuid(), Guid.NewGuid(), 1,
            DeliveryAttemptStatus.Failed, now, Guid.NewGuid(), " ", Guid.NewGuid()));
        var delivered = DeliveryAttempt.Record(Guid.NewGuid(), Guid.NewGuid(), 1, DeliveryAttemptStatus.Delivered,
            now, Guid.NewGuid(), null, Guid.NewGuid());
        Assert.Equal(DeliveryAttemptStatus.Delivered, delivered.Status);
    }
}
