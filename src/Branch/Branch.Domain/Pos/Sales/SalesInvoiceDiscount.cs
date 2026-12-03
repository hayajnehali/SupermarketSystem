using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales;

/// <summary>
/// يمثل لقطة خصم مطبق على الفاتورة؛ لا يرتبط بتعريف العرض الحالي ولا يعيد حسابه لاحقاً.
/// </summary>
public sealed class SalesInvoiceDiscount : EntityBase
{
    private SalesInvoiceDiscount()
    {
    }

    public Guid SalesInvoiceId { get; private set; }
    public Guid? SalesInvoiceLineId { get; private set; }
    public SalesInvoiceDiscountSourceType SourceType { get; private set; }
    public Guid? SourceDefinitionId { get; private set; }
    public long? SourceVersion { get; private set; }
    public string DiscountDescription { get; private set; } = null!;
    public decimal DiscountAmount { get; private set; }
    public DateTime AppliedAtUtc { get; private set; }

    internal static SalesInvoiceDiscount CreateBasket(
        Guid salesInvoiceId,
        SalesInvoiceDiscountSourceType sourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc)
    {
        if (salesInvoiceId == Guid.Empty)
            throw new ArgumentException("Invoice identity cannot be empty.", nameof(salesInvoiceId));
        if (sourceType is not SalesInvoiceDiscountSourceType.BasketPromotion and not SalesInvoiceDiscountSourceType.Coupon)
            throw new ArgumentOutOfRangeException(nameof(sourceType), "Only basket promotions and basket coupons can use line allocations.");
        if (sourceDefinitionId == Guid.Empty)
            throw new ArgumentException("Discount definition identity cannot be empty.", nameof(sourceDefinitionId));
        if (sourceVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceVersion));
        if (string.IsNullOrWhiteSpace(description) || description.Length > 300)
            throw new ArgumentException("Discount description is required and cannot exceed 300 characters.", nameof(description));
        if (discountAmount <= 0 || discountAmount * 1000m != decimal.Truncate(discountAmount * 1000m))
            throw new ArgumentOutOfRangeException(nameof(discountAmount), "Discount amount must be positive and fit decimal(18,3).");
        if (appliedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(appliedAtUtc));

        return new SalesInvoiceDiscount
        {
            SalesInvoiceId = salesInvoiceId,
            SourceType = sourceType,
            SourceDefinitionId = sourceDefinitionId,
            SourceVersion = sourceVersion,
            DiscountDescription = description,
            DiscountAmount = discountAmount,
            AppliedAtUtc = appliedAtUtc
        };
    }
}
