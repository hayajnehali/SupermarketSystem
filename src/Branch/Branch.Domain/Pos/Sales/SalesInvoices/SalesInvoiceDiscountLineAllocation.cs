using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// يحفظ حصة بند الفاتورة من خصم سلة محدد وأساس التوزيع وقت البيع.
/// </summary>
public sealed class SalesInvoiceDiscountLineAllocation : EntityBase
{
    private SalesInvoiceDiscountLineAllocation()
    {
    }

    public Guid SalesInvoiceId { get; private set; }
    public Guid SalesInvoiceDiscountId { get; private set; }
    public Guid SalesInvoiceLineId { get; private set; }
    public decimal AllocationBasisAmount { get; private set; }
    public decimal AllocatedAmount { get; private set; }

    internal static SalesInvoiceDiscountLineAllocation Create(
        Guid salesInvoiceId,
        Guid salesInvoiceDiscountId,
        Guid salesInvoiceLineId,
        decimal allocationBasisAmount,
        decimal allocatedAmount)
    {
        if (salesInvoiceId == Guid.Empty || salesInvoiceDiscountId == Guid.Empty || salesInvoiceLineId == Guid.Empty)
            throw new ArgumentException("Allocation identities cannot be empty.");
        if (allocationBasisAmount <= 0 || allocationBasisAmount * 1000m != decimal.Truncate(allocationBasisAmount * 1000m))
            throw new ArgumentOutOfRangeException(nameof(allocationBasisAmount), "Allocation basis must be positive and fit decimal(18,3).");
        if (allocatedAmount < 0 || allocatedAmount * 1000m != decimal.Truncate(allocatedAmount * 1000m))
            throw new ArgumentOutOfRangeException(nameof(allocatedAmount), "Allocated amount must be non-negative and fit decimal(18,3).");

        return new SalesInvoiceDiscountLineAllocation
        {
            SalesInvoiceId = salesInvoiceId,
            SalesInvoiceDiscountId = salesInvoiceDiscountId,
            SalesInvoiceLineId = salesInvoiceLineId,
            AllocationBasisAmount = allocationBasisAmount,
            AllocatedAmount = allocatedAmount
        };
    }
}
