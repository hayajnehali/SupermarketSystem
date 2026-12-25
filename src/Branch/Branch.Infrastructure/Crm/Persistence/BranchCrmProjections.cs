namespace Branch.Infrastructure.Crm.Persistence;

/// <summary>
/// يسجّل الحد الأدنى من بيانات العميل المنسوخة من المركز لاستخدامها في تنفيذ الطلبات المعيّنة للفرع.
/// </summary>
public sealed class BranchCustomerProjection
{
    private BranchCustomerProjection()
    {
    }

    public Guid CustomerId { get; private set; }
    public Guid UserId { get; private set; }
    public string CustomerNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string NormalizedPhone { get; private set; } = string.Empty;
    public DateTime? PhoneVerifiedAtUtc { get; private set; }
    public string? Email { get; private set; }
    public byte CustomerStatus { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل رصيد نقاط الولاء وأهليتها في الفرع كإسقاط مقروء فقط دون أن يكون مصدر الحقيقة للدفتر.
/// </summary>
public sealed class BranchLoyaltyAccountProjection
{
    private BranchLoyaltyAccountProjection()
    {
    }

    public Guid LoyaltyAccountId { get; private set; }
    public Guid CustomerId { get; private set; }
    public byte AccountStatus { get; private set; }
    public decimal CurrentPointsBalance { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
}

/// <summary>
/// يسجّل حدث نقاط الولاء المحلي الناتج عن بيع غير متصل قبل ترحيله والتحقق منه مركزياً.
/// </summary>
public sealed class BranchLoyaltyPointTransactionProjection
{
    private BranchLoyaltyPointTransactionProjection()
    {
    }

    public Guid LoyaltyPointTransactionId { get; private set; }
    public Guid LoyaltyAccountId { get; private set; }
    public byte TransactionType { get; private set; }
    public decimal PointsDelta { get; private set; }
    public decimal? MonetaryValue { get; private set; }
    public byte SourceType { get; private set; }
    public Guid SourceTransactionId { get; private set; }
    public long RuleVersion { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public string? Reason { get; private set; }
}
