using Branch.Domain.Pricing.Enums;
using Branch.Domain.Pricing.PromotionRedemptions;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pricing.CouponRedemptions;

/// <summary>
/// نوع مصدر استخدام كوبون من قاموسه المستقل.
/// </summary>
public enum CouponRedemptionTransactionType : byte { PosInvoice = 1, OnlineOrder = 2 }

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
    { ArgumentNullException.ThrowIfNull(promotionRedemption); if (couponId == Guid.Empty || transactionId == Guid.Empty || operationId == Guid.Empty || branchId == Guid.Empty || customerId == Guid.Empty) throw new ArgumentException("Optional and required identities cannot be empty."); if (!Enum.IsDefined(transactionType)) throw new ArgumentOutOfRangeException(nameof(transactionType)); if (promotionRedemption.PromotionId != promotionId || promotionRedemption.TransactionId != transactionId || promotionRedemption.CustomerId != customerId || (byte)promotionRedemption.TransactionType != (byte)transactionType) throw new ArgumentException("Coupon and promotion redemption must reference the same promotion, transaction, type and customer.", nameof(promotionRedemption)); if (transactionType == CouponRedemptionTransactionType.OnlineOrder && (!customerId.HasValue || !branchId.HasValue)) throw new ArgumentException("Online coupon redemption requires customer and assigned branch."); EnsureUtc(atUtc); return new() { CouponId = couponId, PromotionRedemptionId = promotionRedemption.Id, CustomerId = customerId, TransactionType = transactionType, TransactionId = transactionId, BranchId = branchId, RedeemedAtUtc = atUtc, OperationId = operationId, Status = RedemptionStatus.Applied }; }
    public void Reverse(DateTime atUtc) { if (Status != RedemptionStatus.Applied) throw new InvalidOperationException("Only applied coupon redemption can be reversed."); EnsureUtc(atUtc); if (atUtc < RedeemedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = RedemptionStatus.Reversed; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
