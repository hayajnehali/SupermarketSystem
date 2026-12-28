using Central.Domain.Organization.Branches;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.PurchaseOrders.Persistence;

/// <summary>
/// يضبط أطوال أمر الشراء وتفرّد رقمه وعلاقته بالمورد والفرع المستلم.
/// </summary>
public sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.Property(x => x.PurchaseOrderNumber).HasMaxLength(40);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.Terms).HasMaxLength(1000);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);
        builder.HasIndex(x => x.PurchaseOrderNumber).IsUnique();
        builder.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
        // Replacing the lines deletes the old rows (TD-55); every approved version stays in its revision.
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

/// <summary>
/// يضبط طول رمز المورد في البند ويضمن أن الوحدة تتبع المنتج.
/// </summary>
public sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.Property(x => x.SupplierProductCodeSnapshot).HasMaxLength(80);
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضمن تفرّد رقم النسخة المعتمدة ضمن أمر الشراء.
/// </summary>
public sealed class PurchaseOrderRevisionConfiguration : IEntityTypeConfiguration<PurchaseOrderRevision>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderRevision> builder)
        => builder.HasIndex(x => new { x.PurchaseOrderId, x.RevisionNumber }).IsUnique();
}

/// <summary>
/// يضبط طول رمز المورد في بند النسخة المعتمدة ويضمن أن الوحدة تتبع المنتج.
/// </summary>
public sealed class PurchaseOrderRevisionLineConfiguration : IEntityTypeConfiguration<PurchaseOrderRevisionLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderRevisionLine> builder)
    {
        builder.Property(x => x.SupplierProductCodeSnapshot).HasMaxLength(80);
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}
