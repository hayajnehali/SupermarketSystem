using Central.Domain.Pricing;
using Xunit;

namespace Central.Domain.UnitTests.Pricing;

/// <summary>
/// اختبارات نشر إصدار الأسعار وعدم تعديل لقطة السعر بعد الاعتماد.
/// </summary>
public sealed class PriceVersionTests
{
    [Fact]
    public void PriceVersion_RequiresPriceBeforeApproval_AndLocksPublishedSnapshot()
    {
        var now = DateTime.UtcNow;
        var version = PriceVersion.Create(1, now, null, Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => version.Approve(Guid.NewGuid(), now));
        version.AddPrice(Guid.NewGuid(), Guid.NewGuid(), null, "JOD", 1.250m, now, null);
        version.Approve(Guid.NewGuid(), now);
        version.Publish(now);
        Assert.Throws<InvalidOperationException>(() => version.AddPrice(Guid.NewGuid(), Guid.NewGuid(), null, "JOD", 2m, now, null));
        version.Supersede();
        Assert.Equal(PriceVersionStatus.Superseded, version.Status);
    }
    [Fact]
    public void PriceVersion_RejectsDuplicateProductUnitBranchAndNegativePrice()
    {
        var now = DateTime.UtcNow; var version = PriceVersion.Create(1, now, null, Guid.NewGuid(), now);
        var product = Guid.NewGuid(); var unit = Guid.NewGuid();
        version.AddPrice(product, unit, null, "JOD", 1m, now, null);
        Assert.Throws<InvalidOperationException>(() => version.AddPrice(product, unit, null, "JOD", 2m, now, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => version.AddPrice(Guid.NewGuid(), Guid.NewGuid(), null, "JOD", -1m, now, null));
    }
}
