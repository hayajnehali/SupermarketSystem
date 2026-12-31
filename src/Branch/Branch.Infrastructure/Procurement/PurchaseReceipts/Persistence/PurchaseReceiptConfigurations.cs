using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Procurement.PurchaseReceipts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.Persistence;

/// <summary>
/// يضبط أطوال الاستلام وفهارس متابعته.
/// </summary>
public sealed class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.Property(x => x.DeliveryNoteNumber).HasMaxLength(80);
        builder.Property(x => x.ExceptionalReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.SourceBranchId, x.Status, x.ReceivedAtUtc });
        builder.HasIndex(x => x.PurchaseOrderId);
    }
}

/// <summary>
/// يضبط دقة التكلفة ومعامل التحويل، وفهارس بنود الاستلام حسب المنتج وبند أمر الشراء.
/// </summary>
public sealed class PurchaseReceiptLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptLine> builder)
    {
        builder.Property(x => x.BaseUnitFactor).HasPrecision(18, 6);
        builder.Property(x => x.BatchCode).HasMaxLength(80);
        builder.HasIndex(x => new { x.PurchaseReceiptId, x.ProductId, x.ProductUnitId });
        builder.HasIndex(x => x.PurchaseOrderLineId);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId);
    }
}
