using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pricing;

/// <summary>
/// نوع مصدر صرف ترويجي من قاموسه المستقل.
/// </summary>
public enum PromotionRedemptionTransactionType : byte { PosInvoice = 1, OnlineOrder = 2 }
/// <summary>
/// نوع مصدر استخدام كوبون من قاموسه المستقل.
/// </summary>
public enum CouponRedemptionTransactionType : byte { PosInvoice = 1, OnlineOrder = 2 }
/// <summary>
/// النتيجة المحلية لصرف قسيمة ترويج أو عكسها.
/// </summary>
public enum RedemptionStatus : byte { Applied = 1, Reversed = 2, Rejected = 3 }

/// <summary>
/// جذر حدث صرف عرض يحتفظ بمرجع العملية وخصمها دون احتسابها مجدداً بعد المزامنة.
/// </summary>
public sealed class PromotionRedemption : AggregateRoot
{
    private PromotionRedemption() { }
    public Guid PromotionId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public PromotionRedemptionTransactionType TransactionType { get; private set; }
    public Guid TransactionId { get; private set; }
    public Guid? TransactionLineId { get; private set; }
    public Guid? BranchId { get; private set; }
    public decimal? AppliedQuantity { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public DateTime AppliedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public RedemptionStatus Status { get; private set; }
    public static PromotionRedemption Apply(Guid promotionId, Guid? customerId, PromotionRedemptionTransactionType transactionType, Guid transactionId, Guid? lineId, Guid? branchId, decimal? quantity, decimal discount, DateTime atUtc, Guid operationId)
    { if (promotionId == Guid.Empty || customerId == Guid.Empty || lineId == Guid.Empty || branchId == Guid.Empty || transactionId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Optional and required transaction identities cannot be empty."); if (!Enum.IsDefined(transactionType)) throw new ArgumentOutOfRangeException(nameof(transactionType)); if (transactionType == PromotionRedemptionTransactionType.OnlineOrder && !customerId.HasValue) throw new ArgumentException("Online redemption requires a customer.", nameof(customerId)); if (transactionType == PromotionRedemptionTransactionType.OnlineOrder && !branchId.HasValue) throw new ArgumentException("Online redemption requires assigned branch context.", nameof(branchId)); if (quantity <= 0 || discount < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (lineId.HasValue && !quantity.HasValue) throw new ArgumentException("Line-level redemption requires an applied quantity.", nameof(quantity)); Utc(atUtc); return new() { PromotionId = promotionId, CustomerId = customerId, TransactionType = transactionType, TransactionId = transactionId, TransactionLineId = lineId, BranchId = branchId, AppliedQuantity = quantity, DiscountAmount = discount, AppliedAtUtc = atUtc, OperationId = operationId, Status = RedemptionStatus.Applied }; }
    public void Reverse(DateTime atUtc) { if (Status != RedemptionStatus.Applied) throw new InvalidOperationException("Only an applied redemption can be reversed."); Utc(atUtc); if (atUtc < AppliedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = RedemptionStatus.Reversed; }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}

/// <summary>
/// جذر استخدام كوبون مرتبط بصرف العرض نفسه وعلى الطلب والعميل نفسيهما.
/// </summary>
public sealed class CouponRedemption : AggregateRoot
{
    private CouponRedemption() { }
    public Guid CouponId { get; private set; }
    public Guid PromotionRedemptionId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public CouponRedemptionTransactionType TransactionType { get; private set; }
    public Guid TransactionId { get; private set; }
    public Guid? BranchId { get; private set; }
    public DateTime RedeemedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public RedemptionStatus Status { get; private set; }
    public static CouponRedemption Apply(Guid couponId, Guid promotionId, Guid? customerId, CouponRedemptionTransactionType transactionType, Guid transactionId, Guid? branchId, DateTime atUtc, Guid operationId, PromotionRedemption promotionRedemption)
    { ArgumentNullException.ThrowIfNull(promotionRedemption); if (couponId == Guid.Empty || transactionId == Guid.Empty || operationId == Guid.Empty || branchId == Guid.Empty || customerId == Guid.Empty) throw new ArgumentException("Optional and required identities cannot be empty."); if (!Enum.IsDefined(transactionType)) throw new ArgumentOutOfRangeException(nameof(transactionType)); if (promotionRedemption.PromotionId != promotionId || promotionRedemption.TransactionId != transactionId || promotionRedemption.CustomerId != customerId || (byte)promotionRedemption.TransactionType != (byte)transactionType) throw new ArgumentException("Coupon and promotion redemption must reference the same promotion, transaction, type and customer.", nameof(promotionRedemption)); if (transactionType == CouponRedemptionTransactionType.OnlineOrder && (!customerId.HasValue || !branchId.HasValue)) throw new ArgumentException("Online coupon redemption requires customer and assigned branch."); Utc(atUtc); return new() { CouponId = couponId, PromotionRedemptionId = promotionRedemption.Id, CustomerId = customerId, TransactionType = transactionType, TransactionId = transactionId, BranchId = branchId, RedeemedAtUtc = atUtc, OperationId = operationId, Status = RedemptionStatus.Applied }; }
    public void Reverse(DateTime atUtc) { if (Status != RedemptionStatus.Applied) throw new InvalidOperationException("Only applied coupon redemption can be reversed."); Utc(atUtc); if (atUtc < RedeemedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = RedemptionStatus.Reversed; }
    private static void Utc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
