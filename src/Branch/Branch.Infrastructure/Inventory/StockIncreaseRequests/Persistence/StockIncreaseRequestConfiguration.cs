using Branch.Domain.Inventory;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.StockIncreaseRequests.Persistence;

/// <summary>
/// يضبط طلب زيادة المخزون الفرعي ويربط المنتج بوحدته المحلية.
/// </summary>
public sealed class StockIncreaseRequestConfiguration : IEntityTypeConfiguration<StockIncreaseRequest>
{
    public void Configure(EntityTypeBuilder<StockIncreaseRequest> builder)
    {
        builder.ToTable("StockIncreaseRequests", "inventory", table =>
        {
            table.HasCheckConstraint("CK_StockIncreaseRequests_RequestStatus_Code", "[RequestStatus] IN (1,2,3,4,5,6)");
            table.HasCheckConstraint("CK_StockIncreaseRequests_RequestedQuantity_Positive", "[RequestedQuantity] > 0");
        });
        builder.HasKey(x => x.Id).HasName("PK_StockIncreaseRequests");
        builder.Property(x => x.Id).HasColumnName("StockIncreaseRequestId").ValueGeneratedNever();
        builder.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.Status).HasColumnName("RequestStatus").HasConversion<byte>();
        builder.Property<DateTime?>("ReceivedAtCentralUtc").HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}
