using Branch.Domain.Procurement;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Procurement.PurchaseRequests.Persistence;

/// <summary>
/// يضبط طلب الشراء الفرعي وبنوده التابعة ضمن معرّف الطلب المحلي.
/// </summary>
public sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.ToTable("PurchaseRequests", "procurement", table =>
            table.HasCheckConstraint("CK_PurchaseRequests_RequestStatus_Code", "[RequestStatus] IN (1,2,3,4,5)"));
        builder.HasKey(x => x.Id).HasName("PK_PurchaseRequests");
        builder.Property(x => x.Id).HasColumnName("PurchaseRequestId").ValueGeneratedNever();
        builder.Property(x => x.SubmittedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.RequestReason).HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>().IsRequired();
        builder.Property<DateTime?>("ReceivedAtCentralUtc").HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.Status, x.SubmittedAtUtc });
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey("PurchaseRequestId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يضبط كمية بند طلب الشراء ومراجع المنتج والوحدة المحليين.
/// </summary>
public sealed class PurchaseRequestLineConfiguration : IEntityTypeConfiguration<PurchaseRequestLine>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestLine> builder)
    {
        builder.ToTable("PurchaseRequestLines", "procurement", table =>
            table.HasCheckConstraint("CK_PurchaseRequestLines_RequestedQuantity_Positive", "[RequestedQuantity] > 0"));
        builder.HasKey(x => x.Id).HasName("PK_PurchaseRequestLines");
        builder.Property(x => x.Id).HasColumnName("PurchaseRequestLineId").ValueGeneratedNever();
        builder.Property<Guid>("PurchaseRequestId").IsRequired();
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.LineReason).HasMaxLength(500);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasAlternateKey("PurchaseRequestId", nameof(PurchaseRequestLine.Id)).HasName("AK_PurchaseRequestLines_Request_Line");
        builder.HasIndex("PurchaseRequestId", nameof(PurchaseRequestLine.ProductId), nameof(PurchaseRequestLine.ProductUnitId));
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}
