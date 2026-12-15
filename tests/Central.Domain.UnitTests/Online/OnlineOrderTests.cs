using Central.Domain.Online;
using Xunit;

namespace Central.Domain.UnitTests.Online;

/// <summary>
/// اختبارات لقطات الطلب وثبات محتواه ومسارات التوصيل والاستلام.
/// </summary>
public sealed class OnlineOrderTests
{
    [Fact]
    public void ConfirmedOrder_LocksContentsAndEnforcesFulfillmentPath()
    {
        var now = DateTime.UtcNow;
        var order = OnlineOrder.Create("ORD-1", Guid.NewGuid(), Guid.NewGuid(), OrderSourceType.OnlineStore, OrderFulfillmentType.BranchPickup, now);
        order.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-1", "Product", 2m, 1.5m, 3m, 0m);
        order.Confirm(now, true);
        Assert.Throws<InvalidOperationException>(() => order.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-2", "Other", 1m, 1m, 1m, 0m));
        Assert.Throws<InvalidOperationException>(() => order.TransitionTo(OrderStatus.OutForDelivery, now, null, null, null, Guid.NewGuid()));
        order.TransitionTo(OrderStatus.Preparing, now, Guid.NewGuid(), null, null, Guid.NewGuid());
        order.TransitionTo(OrderStatus.Ready, now, Guid.NewGuid(), null, null, Guid.NewGuid());
        order.TransitionTo(OrderStatus.PickupCompleted, now, Guid.NewGuid(), null, null, Guid.NewGuid());
        Assert.Equal(OrderStatus.PickupCompleted, order.Status);
    }
}
