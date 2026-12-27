using Branch.Domain.Procurement.PurchaseReceipts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.Persistence;

/// <summary>
/// يضبط طول سبب الاستلام الاستثنائي وفهارس متابعة الاستلام.
/// </summary>
public sealed class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.Property(x => x.ExceptionalReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.SourceBranchId, x.Status, x.ReceivedAtUtc });
        builder.HasIndex(x => x.PurchaseOrderId);
    }
}

/// <summary>
/// يضبط فهارس بنود الاستلام حسب المنتج وبند أمر الشراء.
/// </summary>
public sealed class PurchaseReceiptLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptLine> builder)
    {
        builder.HasIndex(x => new { x.PurchaseReceiptId, x.ProductId, x.ProductUnitId });
        builder.HasIndex(x => x.PurchaseOrderLineId);
    }
}
