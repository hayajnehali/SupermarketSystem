using Central.Domain.Crm;
using Xunit;

namespace Central.Domain.UnitTests.Crm;

/// <summary>
/// اختبارات دفتر نقاط الولاء وتخصيص الاسترداد على الدفعات ومنع استخدام النقاط المنتهية.
/// </summary>
public sealed class LoyaltyAccountTests
{
    [Fact]
    public void Redeem_ConsumesSpecificLotsAndBalanceIsDerivedFromRemainingPoints()
    {
        var now = DateTime.UtcNow;
        var account = LoyaltyAccount.Create(Guid.NewGuid(), Guid.NewGuid(), now);
        account.Earn(10m, Guid.NewGuid(), now, now.AddDays(30), Guid.NewGuid());
        var lot = Assert.Single(account.Lots);
        account.Redeem(4m, Guid.NewGuid(), new Dictionary<Guid, decimal> { [lot.Id] = 4m }, now, Guid.NewGuid());
        Assert.Equal(6m, account.AvailablePoints);
        Assert.Equal(2, account.Transactions.Count);
        Assert.Single(account.Allocations);
    }
    [Fact]
    public void ExpiredLot_CannotBeRedeemedAndCanBeExpiredOnlyAfterExpiry()
    {
        var now = DateTime.UtcNow; var account = LoyaltyAccount.Create(Guid.NewGuid(), Guid.NewGuid(), now);
        account.Earn(5m, Guid.NewGuid(), now, now.AddDays(1), Guid.NewGuid());
        var lot = Assert.Single(account.Lots);
        Assert.Throws<InvalidOperationException>(() => account.ExpireLot(lot.Id, now, Guid.NewGuid()));
        var afterExpiry = now.AddDays(1);
        Assert.Throws<InvalidOperationException>(() => account.Redeem(1m, Guid.NewGuid(), new Dictionary<Guid, decimal> { [lot.Id] = 1m }, afterExpiry, Guid.NewGuid()));
        account.ExpireLot(lot.Id, afterExpiry, Guid.NewGuid());
        Assert.Equal(0m, account.AvailablePoints);
    }
}
