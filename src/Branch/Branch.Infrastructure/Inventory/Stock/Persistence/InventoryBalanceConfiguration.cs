using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Stock.Persistence;

/// <summary>
/// يضبط إسقاط الرصيد التشغيلي ومفاتيحه المركبة وحدود كميات المخزون.
/// </summary>
public sealed class InventoryBalanceConfiguration : IEntityTypeConfiguration<InventoryBalance>
{
    public void Configure(EntityTypeBuilder<InventoryBalance> builder)
    {
        builder.ToTable("InventoryBalances", "inventory", table =>
        {
            table.HasCheckConstraint(
                "CK_InventoryBalances_QuantityBuckets_NonNegative",
                "[OnHandQuantity] >= 0 AND [ReservedQuantity] >= 0 AND [QuarantinedQuantity] >= 0 AND [OtherUnavailableQuantity] >= 0");
            table.HasCheckConstraint(
                "CK_InventoryBalances_UnavailableBuckets_WithinOnHand",
                "[ReservedQuantity] + [QuarantinedQuantity] + [OtherUnavailableQuantity] <= [OnHandQuantity]");
        });

        builder.HasKey(x => x.Id).HasName("PK_InventoryBalances");
        builder.Property(x => x.Id).HasColumnName("InventoryBalanceId").ValueGeneratedNever();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.WarehouseLocationId).IsRequired();
        builder.Property(x => x.InventoryBatchId).IsRequired();
        builder.Property(x => x.OnHandQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.ReservedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.QuarantinedQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.OtherUnavailableQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.Ignore(x => x.AvailableQuantity);

        builder.HasIndex(x => new
            {
                x.ProductId,
                x.ProductUnitId,
                x.WarehouseLocationId,
                x.InventoryBatchId
            })
            .IsUnique();

        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.InventoryBatchId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
