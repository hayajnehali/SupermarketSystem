using Central.Domain.Organization.Branches;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.BranchPurchaseReceipts.Persistence;

/// <summary>
/// يمنع تكرار استلام الفرع في المركز، ويضبط أطواله وعلاقته بالفرع وأمر الشراء.
/// </summary>
public sealed class BranchPurchaseReceiptConfiguration : IEntityTypeConfiguration<BranchPurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<BranchPurchaseReceipt> builder)
    {
        builder.Property(x => x.DeliveryNoteNumber).HasMaxLength(80);
        builder.HasIndex(x => x.PurchaseReceiptId).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
        builder.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId);
    }
}

/// <summary>
/// يضبط بند الاستلام ويضمن أن الوحدة تتبع المنتج؛ لا علاقة مع بند الأمر لأن تعديل الأمر يحذف بنوده السابقة.
/// </summary>
public sealed class BranchPurchaseReceiptLineConfiguration : IEntityTypeConfiguration<BranchPurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<BranchPurchaseReceiptLine> builder)
    {
        builder.Property(x => x.BatchCode).HasMaxLength(80);
        builder.HasIndex(x => x.PurchaseReceiptLineId).IsUnique();
        builder.HasIndex(x => x.PurchaseOrderLineId);
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}
