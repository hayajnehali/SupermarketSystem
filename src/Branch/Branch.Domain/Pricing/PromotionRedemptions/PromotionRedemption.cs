using Branch.Domain.Pricing.Enums;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pricing.PromotionRedemptions;

/// <summary>
/// نوع مصدر صرف ترويجي من قاموسه المستقل.
/// </summary>
public enum PromotionRedemptionTransactionType : byte { PosInvoice = 1, OnlineOrder = 2 }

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
    { if (promotionId == Guid.Empty || customerId == Guid.Empty || lineId == Guid.Empty || branchId == Guid.Empty || transactionId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Optional and required transaction identities cannot be empty."); if (!Enum.IsDefined(transactionType)) throw new ArgumentOutOfRangeException(nameof(transactionType)); if (transactionType == PromotionRedemptionTransactionType.OnlineOrder && !customerId.HasValue) throw new ArgumentException("Online redemption requires a customer.", nameof(customerId)); if (transactionType == PromotionRedemptionTransactionType.OnlineOrder && !branchId.HasValue) throw new ArgumentException("Online redemption requires assigned branch context.", nameof(branchId)); if (quantity <= 0 || discount < 0) throw new ArgumentOutOfRangeException(nameof(quantity)); if (lineId.HasValue && !quantity.HasValue) throw new ArgumentException("Line-level redemption requires an applied quantity.", nameof(quantity)); EnsureUtc(atUtc); return new() { PromotionId = promotionId, CustomerId = customerId, TransactionType = transactionType, TransactionId = transactionId, TransactionLineId = lineId, BranchId = branchId, AppliedQuantity = quantity, DiscountAmount = discount, AppliedAtUtc = atUtc, OperationId = operationId, Status = RedemptionStatus.Applied }; }
    public void Reverse(DateTime atUtc) { if (Status != RedemptionStatus.Applied) throw new InvalidOperationException("Only an applied redemption can be reversed."); EnsureUtc(atUtc); if (atUtc < AppliedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc)); Status = RedemptionStatus.Reversed; }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
