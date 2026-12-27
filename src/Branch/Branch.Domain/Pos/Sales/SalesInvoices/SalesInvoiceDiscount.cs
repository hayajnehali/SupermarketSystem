using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يمثل مكون خصم مطبقاً على الفاتورة، مع حفظ مصدره ووصفه وإصداره وقيمته وقت البيع.
/// لا يرتبط بتعريف العرض الحالي ولا يعيد حسابه لاحقاً.
/// </summary>
public sealed class SalesInvoiceDiscount : EntityBase
{
    private SalesInvoiceDiscount()
    {
    }

    public Guid SalesInvoiceId { get; private set; }
    public Guid? SalesInvoiceLineId { get; private set; }
    public DiscountSourceType DiscountSourceType { get; private set; }
    public Guid? SourceDefinitionId { get; private set; }
    public long? SourceVersion { get; private set; }
    public string DiscountDescription { get; private set; } = null!;
    public decimal DiscountAmount { get; private set; }
    public DateTime AppliedAtUtc { get; private set; }

    internal static SalesInvoiceDiscount CreateLineDiscount(
        Guid salesInvoiceId,
        Guid salesInvoiceLineId,
        DiscountSourceType discountSourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc)
    {
        if (salesInvoiceLineId == Guid.Empty)
            throw new ArgumentException("Invoice line identity cannot be empty.", nameof(salesInvoiceLineId));
        if (discountSourceType is not DiscountSourceType.ProductPromotion and not DiscountSourceType.Coupon)
            throw new ArgumentOutOfRangeException(nameof(discountSourceType), "Only product promotions and line-scoped coupons can be applied to an invoice line.");

        return Create(
            salesInvoiceId, salesInvoiceLineId, discountSourceType, sourceDefinitionId,
            sourceVersion, description, discountAmount, appliedAtUtc);
    }

    internal static SalesInvoiceDiscount CreateBasket(
        Guid salesInvoiceId,
        DiscountSourceType discountSourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc)
    {
        if (discountSourceType is not DiscountSourceType.BasketPromotion and not DiscountSourceType.Coupon)
            throw new ArgumentOutOfRangeException(nameof(discountSourceType), "Only basket promotions and basket coupons can use line allocations.");

        return Create(
            salesInvoiceId, null, discountSourceType, sourceDefinitionId,
            sourceVersion, description, discountAmount, appliedAtUtc);
    }

    private static SalesInvoiceDiscount Create(
        Guid salesInvoiceId,
        Guid? salesInvoiceLineId,
        DiscountSourceType discountSourceType,
        Guid? sourceDefinitionId,
        long? sourceVersion,
        string description,
        decimal discountAmount,
        DateTime appliedAtUtc)
    {
        if (salesInvoiceId == Guid.Empty)
            throw new ArgumentException("Invoice identity cannot be empty.", nameof(salesInvoiceId));
        if (sourceDefinitionId == Guid.Empty)
            throw new ArgumentException("Discount definition identity cannot be empty.", nameof(sourceDefinitionId));
        if (sourceVersion.HasValue && sourceVersion.Value <= 0)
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
            SalesInvoiceLineId = salesInvoiceLineId,
            DiscountSourceType = discountSourceType,
            SourceDefinitionId = sourceDefinitionId,
            SourceVersion = sourceVersion,
            DiscountDescription = description,
            DiscountAmount = discountAmount,
            AppliedAtUtc = appliedAtUtc
        };
    }
}
