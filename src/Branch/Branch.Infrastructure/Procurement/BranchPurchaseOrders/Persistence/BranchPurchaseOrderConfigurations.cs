using Branch.Domain.Procurement.BranchPurchaseOrders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.BranchPurchaseOrders.Persistence;

/// <summary>
/// يضبط أطوال أمر الشراء بحدود المركز ويمنع تكراره في الفرع.
/// </summary>
public sealed class BranchPurchaseOrderConfiguration : IEntityTypeConfiguration<BranchPurchaseOrder>
{
    public void Configure(EntityTypeBuilder<BranchPurchaseOrder> builder)
    {
        builder.Property(x => x.PurchaseOrderNumber).HasMaxLength(40);
        builder.Property(x => x.SupplierName).HasMaxLength(200);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.PurchaseOrderId).IsUnique();
        // A new revision deletes the old rows (TD-55); Central keeps every revision.
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.BranchPurchaseOrderId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

/// <summary>
/// يضبط طول رمز المنتج عند المورد؛ لا علاقة مع المنتج لأن الأمر قد يصل قبل منتجه، أو يكون منتجه معزولاً.
/// </summary>
public sealed class BranchPurchaseOrderLineConfiguration : IEntityTypeConfiguration<BranchPurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<BranchPurchaseOrderLine> builder)
        => builder.Property(x => x.SupplierProductCode).HasMaxLength(80);
}
