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
        account.Earn(10m, LoyaltySourceType.OnlineOrder, Guid.NewGuid(), 1, now, now.AddDays(30), Guid.NewGuid());
        var lot = Assert.Single(account.Lots);
        account.Redeem(4m, Guid.NewGuid(), 1, null, new Dictionary<Guid, decimal> { [lot.Id] = 4m }, now, Guid.NewGuid());
        Assert.Equal(6m, account.AvailablePoints);
        Assert.Equal(2, account.Transactions.Count);
        Assert.Single(account.Allocations);
    }
    [Fact]
    public void SalesReturn_ReversesUnspentEarnedPointsAndRestoresPreviouslyRedeemedPoints()
    {
        var now = DateTime.UtcNow; var account = LoyaltyAccount.Create(Guid.NewGuid(), Guid.NewGuid(), now);
        account.Earn(10m, LoyaltySourceType.OnlineOrder, Guid.NewGuid(), 1, now, now.AddDays(30), Guid.NewGuid());
        var lot = Assert.Single(account.Lots);
        account.Redeem(4m, Guid.NewGuid(), 1, null, new Dictionary<Guid, decimal> { [lot.Id] = 4m }, now, Guid.NewGuid());
        account.ReverseEarn(2m, Guid.NewGuid(), 1, "Returned goods",
            new Dictionary<Guid, decimal> { [lot.Id] = 2m }, now, Guid.NewGuid());
        Assert.Equal(4m, account.AvailablePoints);
        account.RestoreRedeemedPoints(1m, Guid.NewGuid(), 1, "Refunded redeemed points",
            new Dictionary<Guid, decimal> { [lot.Id] = 1m }, now, Guid.NewGuid());
        Assert.Equal(5m, account.AvailablePoints);
        Assert.Contains(account.Transactions, x => x.TransactionType == LoyaltyTransactionType.EarnReversal);
        Assert.Contains(account.Transactions, x => x.TransactionType == LoyaltyTransactionType.RedeemReversal);
    }
    [Fact]
    public void ExpiredLot_CannotBeRedeemedAndExpiryPostsImmutableTransaction()
    {
        var now = DateTime.UtcNow; var account = LoyaltyAccount.Create(Guid.NewGuid(), Guid.NewGuid(), now);
        account.Earn(5m, LoyaltySourceType.OnlineOrder, Guid.NewGuid(), 1, now, now.AddDays(1), Guid.NewGuid());
        var lot = Assert.Single(account.Lots);
        Assert.Throws<InvalidOperationException>(() => account.ExpireLot(lot.Id, now, 1, Guid.NewGuid()));
        var afterExpiry = now.AddDays(1);
        Assert.Throws<InvalidOperationException>(() => account.Redeem(1m, Guid.NewGuid(), 1, null,
            new Dictionary<Guid, decimal> { [lot.Id] = 1m }, afterExpiry, Guid.NewGuid()));
        account.ExpireLot(lot.Id, afterExpiry, 1, Guid.NewGuid());
        Assert.Equal(0m, account.AvailablePoints);
        Assert.Equal(LoyaltyTransactionType.Expire, account.Transactions.Last().TransactionType);
        Assert.Empty(account.Allocations);
    }
}
