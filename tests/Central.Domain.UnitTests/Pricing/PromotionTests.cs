using Central.Domain.Pricing;
using Xunit;

namespace Central.Domain.UnitTests.Pricing;

/// <summary>
/// اختبارات شروط العرض ومكافآته وثبات النسخة بعد الاعتماد.
/// </summary>
public sealed class PromotionTests
{
    [Fact]
    public void Promotion_RequiresRewardAndLocksDefinitionAfterApproval()
    {
        var now = DateTime.UtcNow;
        var promotion = Promotion.Create(Guid.NewGuid(), "PROMO-1", 1, "Promotion", PromotionScope.ProductLevel,
            now, now.AddDays(7), PromotionCombinationMode.ExclusiveBest, 10);
        Assert.Throws<InvalidOperationException>(() => promotion.Approve(Guid.NewGuid(), now));
        promotion.AddCondition(0, PromotionLogicalOperator.And, PromotionConditionType.MinimumQuantity,
            PromotionConditionOperator.GreaterOrEqual, minimumQuantity: 2m);
        promotion.AddReward(PromotionRewardType.PercentageDiscount, percent: 10m);
        promotion.Approve(Guid.NewGuid(), now);
        Assert.Equal(PromotionStatus.Approved, promotion.Status);
        promotion.Activate(now);
        Assert.Equal(PromotionStatus.Active, promotion.Status);
        Assert.Throws<InvalidOperationException>(() => promotion.AddReward(PromotionRewardType.FixedMonetaryDiscount, amount: 1m));
    }
    [Fact]
    public void Promotion_RejectsInvalidTypedConditionAndRewardValues()
    {
        var now = DateTime.UtcNow;
        var promotion = Promotion.Create(Guid.NewGuid(), "PROMO-1", 1, "Promotion", PromotionScope.ProductLevel,
            now, now.AddDays(7), PromotionCombinationMode.ExclusiveBest, 1);
        Assert.Throws<ArgumentException>(() => promotion.AddCondition(0, PromotionLogicalOperator.And,
            PromotionConditionType.ProductMatch, PromotionConditionOperator.Equals));
        Assert.Throws<ArgumentOutOfRangeException>(() => promotion.AddReward(PromotionRewardType.PercentageDiscount, percent: 101m));
    }
}
