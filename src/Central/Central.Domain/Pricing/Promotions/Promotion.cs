using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Pricing.Promotions;

public enum PromotionScope : byte { ProductLevel = 1, BasketLevel = 2 }
public enum PromotionStatus : byte { Draft = 1, Approved = 2, Scheduled = 3, Active = 4, Expired = 5, Deactivated = 6 }
public enum PromotionCombinationMode : byte { ExclusiveBest = 1, ExplicitStack = 2 }
public enum PromotionConditionType : byte { ProductMatch = 1, CategoryMatch = 2, MinimumQuantity = 3, MinimumBasketAmount = 4 }
public enum PromotionConditionOperator : byte { Equals = 1, In = 2, GreaterThan = 3, GreaterOrEqual = 4, LessThan = 5, LessOrEqual = 6, Between = 7 }
public enum PromotionLogicalOperator : byte { And = 1, Or = 2 }
public enum PromotionRewardType : byte { PercentageDiscount = 1, FixedMonetaryDiscount = 2, FixedUnitPrice = 3, FreeBonusQuantity = 4 }

/// <summary>
/// شرط ترويجي تابع للعرض؛ يحتفظ بنوع الشرط وقيمته المنظمة دون تخزين تعبير قابل للتنفيذ.
/// </summary>
public sealed class PromotionCondition : EntityBase
{
    private PromotionCondition() { }
    public int ConditionGroup { get; private set; }
    public PromotionLogicalOperator LogicalOperator { get; private set; }
    public PromotionConditionType ConditionType { get; private set; }
    public PromotionConditionOperator Operator { get; private set; }
    public Guid? ProductId { get; private set; }
    public Guid? ProductCategoryId { get; private set; }
    public decimal? MinimumQuantity { get; private set; }
    public decimal? MinimumOrderAmount { get; private set; }
    public string? ValueText { get; private set; }
    public decimal? ValueNumber { get; private set; }
    public bool IsActive { get; private set; } = true;

    internal static PromotionCondition Create(int group, PromotionLogicalOperator logical, PromotionConditionType type, PromotionConditionOperator op,
        Guid? productId, Guid? categoryId, decimal? minimumQuantity, decimal? minimumOrderAmount, string? valueText, decimal? valueNumber)
    {
        if (group < 0) throw new ArgumentOutOfRangeException(nameof(group));
        if (!Enum.IsDefined(logical) || !Enum.IsDefined(type) || !Enum.IsDefined(op)) throw new ArgumentOutOfRangeException(nameof(type));
        if (productId == Guid.Empty || categoryId == Guid.Empty) throw new ArgumentException("Optional product/category identities cannot be empty.");
        if (minimumQuantity < 0 || minimumOrderAmount < 0) throw new ArgumentOutOfRangeException(nameof(minimumQuantity));
        if (valueText?.Length > 500) throw new ArgumentOutOfRangeException(nameof(valueText));
        switch (type)
        {
            case PromotionConditionType.ProductMatch when !productId.HasValue || categoryId.HasValue || op is not (PromotionConditionOperator.Equals or PromotionConditionOperator.In):
                throw new ArgumentException("ProductMatch requires a product and Equals/In operator only.");
            case PromotionConditionType.CategoryMatch when !categoryId.HasValue || productId.HasValue || op is not (PromotionConditionOperator.Equals or PromotionConditionOperator.In):
                throw new ArgumentException("CategoryMatch requires a category and Equals/In operator only.");
            case PromotionConditionType.MinimumQuantity when !minimumQuantity.HasValue || minimumQuantity <= 0 || productId.HasValue || categoryId.HasValue:
                throw new ArgumentException("MinimumQuantity requires a positive quantity threshold and no direct product/category scope.");
            case PromotionConditionType.MinimumBasketAmount when !minimumOrderAmount.HasValue || minimumOrderAmount < 0 || productId.HasValue || categoryId.HasValue:
                throw new ArgumentException("MinimumBasketAmount requires a non-negative amount threshold and no direct product/category scope.");
        }
        return new PromotionCondition { ConditionGroup = group, LogicalOperator = logical, ConditionType = type, Operator = op,
            ProductId = productId, ProductCategoryId = categoryId, MinimumQuantity = minimumQuantity,
            MinimumOrderAmount = minimumOrderAmount, ValueText = valueText, ValueNumber = valueNumber };
    }
}

/// <summary>
/// مكافأة العرض الترويجي؛ لا تخزن شيفرة أو تعبيراً قابلاً للتنفيذ وتتحقق من حقول نوع المكافأة.
/// </summary>
public sealed class PromotionReward : EntityBase
{
    private PromotionReward() { }
    public PromotionRewardType RewardType { get; private set; }
    public Guid? TargetProductId { get; private set; }
    public Guid? TargetProductUnitId { get; private set; }
    public decimal? DiscountPercent { get; private set; }
    public decimal? DiscountAmount { get; private set; }
    public decimal? FixedUnitPrice { get; private set; }
    public decimal? RewardQuantity { get; private set; }
    public decimal? MaximumDiscountAmount { get; private set; }

    internal static PromotionReward Create(PromotionRewardType type, Guid? targetProductId, Guid? targetUnitId, decimal? percent,
        decimal? amount, decimal? fixedPrice, decimal? quantity, decimal? maximumDiscount)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (targetProductId == Guid.Empty || targetUnitId == Guid.Empty) throw new ArgumentException("Optional target identities cannot be empty.");
        if (targetUnitId.HasValue && !targetProductId.HasValue) throw new ArgumentException("A target unit requires a target product.");
        if (maximumDiscount < 0) throw new ArgumentOutOfRangeException(nameof(maximumDiscount));
        var populated = new[] { percent.HasValue, amount.HasValue, fixedPrice.HasValue, quantity.HasValue }.Count(x => x);
        if (populated != 1) throw new ArgumentException("Exactly one reward value must be supplied.");
        switch (type)
        {
            case PromotionRewardType.PercentageDiscount when !percent.HasValue || percent <= 0 || percent > 100:
                throw new ArgumentOutOfRangeException(nameof(percent), "Percentage discount must be greater than zero and no more than 100.");
            case PromotionRewardType.FixedMonetaryDiscount when !amount.HasValue || amount <= 0:
                throw new ArgumentOutOfRangeException(nameof(amount));
            case PromotionRewardType.FixedUnitPrice when !fixedPrice.HasValue || fixedPrice < 0:
                throw new ArgumentOutOfRangeException(nameof(fixedPrice));
            case PromotionRewardType.FreeBonusQuantity when !quantity.HasValue || quantity <= 0:
                throw new ArgumentOutOfRangeException(nameof(quantity));
        }
        return new PromotionReward { RewardType = type, TargetProductId = targetProductId, TargetProductUnitId = targetUnitId,
            DiscountPercent = percent, DiscountAmount = amount, FixedUnitPrice = fixedPrice, RewardQuantity = quantity,
            MaximumDiscountAmount = maximumDiscount };
    }
}

/// <summary>
/// جذر العرض الترويجي المركزي؛ يدير شروطه ومكافآته وفترة سريانه وسياسة الدمج الصريحة.
/// </summary>
public sealed class Promotion : AggregateRoot
{
    private readonly List<PromotionCondition> _conditions = [];
    private readonly List<PromotionReward> _rewards = [];
    private Promotion() { }
    public Guid PromotionVersionId { get; private set; }
    public string PromotionCode { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public PromotionScope Scope { get; private set; }
    public PromotionStatus Status { get; private set; } = PromotionStatus.Draft;
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime EffectiveToUtc { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public PromotionCombinationMode CombinationMode { get; private set; }
    public bool CanCombineWithProductPromotions { get; private set; }
    public bool CanCombineWithBasketPromotions { get; private set; }
    public bool CanCombineWithCoupons { get; private set; }
    public decimal? MaxBenefitQuantityPerOrder { get; private set; }
    public decimal? MaxBenefitQuantityPerCustomer { get; private set; }
    public int? MaxUsesPerCustomer { get; private set; }
    public int Priority { get; private set; }
    public IReadOnlyCollection<PromotionCondition> Conditions => _conditions.AsReadOnly();
    public IReadOnlyCollection<PromotionReward> Rewards => _rewards.AsReadOnly();

    public static Promotion Create(Guid versionId, string code, int version, string name, PromotionScope scope,
        DateTime fromUtc, DateTime toUtc, PromotionCombinationMode combinationMode, int priority,
        string? description = null, bool canCombineWithProductPromotions = false, bool canCombineWithBasketPromotions = false,
        bool canCombineWithCoupons = false, decimal? maxPerOrder = null, decimal? maxPerCustomer = null, int? maxUsesPerCustomer = null)
    {
        if (versionId == Guid.Empty) throw new ArgumentException("Promotion version identity cannot be empty.", nameof(versionId));
        EnsureRequiredText(code, 60, nameof(code)); EnsureRequiredText(name, 160, nameof(name)); if (description?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(description));
        if (version <= 0) throw new ArgumentOutOfRangeException(nameof(version));
        if (!Enum.IsDefined(scope) || !Enum.IsDefined(combinationMode)) throw new ArgumentOutOfRangeException(nameof(scope));
        EnsureUtc(fromUtc, nameof(fromUtc)); EnsureUtc(toUtc, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc));
        if (maxPerOrder < 0 || maxPerCustomer < 0 || maxUsesPerCustomer < 0) throw new ArgumentOutOfRangeException(nameof(maxPerOrder));
        return new Promotion { PromotionVersionId = versionId, PromotionCode = code, Version = version, Name = name, Description = description,
            Scope = scope, EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc, CombinationMode = combinationMode, Priority = priority,
            CanCombineWithProductPromotions = canCombineWithProductPromotions, CanCombineWithBasketPromotions = canCombineWithBasketPromotions,
            CanCombineWithCoupons = canCombineWithCoupons, MaxBenefitQuantityPerOrder = maxPerOrder,
            MaxBenefitQuantityPerCustomer = maxPerCustomer, MaxUsesPerCustomer = maxUsesPerCustomer };
    }
    public void AddCondition(int group, PromotionLogicalOperator logical, PromotionConditionType type, PromotionConditionOperator op,
        Guid? productId = null, Guid? categoryId = null, decimal? minimumQuantity = null, decimal? minimumOrderAmount = null,
        string? valueText = null, decimal? valueNumber = null)
    {
        EnsureDraft(); _conditions.Add(PromotionCondition.Create(group, logical, type, op, productId, categoryId, minimumQuantity, minimumOrderAmount, valueText, valueNumber));
    }
    public void AddReward(PromotionRewardType type, Guid? targetProductId = null, Guid? targetUnitId = null, decimal? percent = null,
        decimal? amount = null, decimal? fixedPrice = null, decimal? quantity = null, decimal? maximumDiscount = null)
    {
        EnsureDraft(); _rewards.Add(PromotionReward.Create(type, targetProductId, targetUnitId, percent, amount, fixedPrice, quantity, maximumDiscount));
    }
    public void Approve(Guid actorId, DateTime approvedAtUtc)
    {
        EnsureDraft(); if (_rewards.Count == 0) throw new InvalidOperationException("A promotion requires at least one reward.");
        EnsureIdentity(actorId, nameof(actorId)); EnsureUtc(approvedAtUtc, nameof(approvedAtUtc));
        if (approvedAtUtc >= EffectiveToUtc) throw new ArgumentOutOfRangeException(nameof(approvedAtUtc));
        ApprovedAtUtc = approvedAtUtc; ApprovedByUserId = actorId; Status = PromotionStatus.Approved;
    }
    public void Schedule(DateTime atUtc)
    {
        if (Status != PromotionStatus.Approved) throw new InvalidOperationException("Only an approved promotion can be scheduled.");
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc >= EffectiveFromUtc || atUtc >= EffectiveToUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        Status = PromotionStatus.Scheduled;
    }
    public void Activate(DateTime atUtc)
    {
        if (Status is not (PromotionStatus.Approved or PromotionStatus.Scheduled)) throw new InvalidOperationException("Only an approved or scheduled promotion can be activated.");
        EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < EffectiveFromUtc || atUtc >= EffectiveToUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        Status = PromotionStatus.Active;
    }
    public void Expire(DateTime atUtc)
    {
        if (Status is not (PromotionStatus.Approved or PromotionStatus.Active or PromotionStatus.Scheduled)) throw new InvalidOperationException("Only an approved, active or scheduled promotion can expire.");
        EnsureUtc(atUtc, nameof(atUtc)); if (atUtc < EffectiveToUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        Status = PromotionStatus.Expired;
    }
    public void Deactivate()
    {
        if (Status is not (PromotionStatus.Active or PromotionStatus.Scheduled or PromotionStatus.Approved)) throw new InvalidOperationException("Promotion cannot be deactivated from its current state.");
        Status = PromotionStatus.Deactivated;
    }
    private void EnsureDraft() { if (Status != PromotionStatus.Draft) throw new InvalidOperationException("Approved promotion versions are immutable."); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
