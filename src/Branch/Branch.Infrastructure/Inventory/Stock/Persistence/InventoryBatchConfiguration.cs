using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Procurement;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Stock.Persistence;

/// <summary>
/// يضبط سجل دفعة المخزون وبدائل مفاتيحها وقيود الكمية والحالة ومصدر الاستلام.
/// </summary>
public sealed class InventoryBatchConfiguration : IEntityTypeConfiguration<InventoryBatch>
{
    public void Configure(EntityTypeBuilder<InventoryBatch> builder)
    {
        builder.ToTable("InventoryBatches", "inventory", table =>
        {
            table.HasCheckConstraint("CK_InventoryBatches_OriginalQuantity_Positive", "[OriginalQuantity] > 0");
            table.HasCheckConstraint("CK_InventoryBatches_UnitCost_NonNegative", "[UnitCost] >= 0");
            table.HasCheckConstraint("CK_InventoryBatches_BatchStatus_Code", "[BatchStatus] IN (1, 2, 3, 4, 5)");
        });

        builder.HasKey(x => x.Id).HasName("PK_InventoryBatches");
        builder.Property(x => x.Id).HasColumnName("InventoryBatchId").ValueGeneratedNever();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.WarehouseId).IsRequired();
        builder.Property(x => x.SourcePurchaseReceiptLineId);
        builder.Property(x => x.SourceStockTransferLineId);
        builder.Property(x => x.SourceStockTransferReceiptLineId);
        builder.Property(x => x.SourceStocktakeVarianceDecisionAllocationId);
        builder.Property(x => x.BatchCode).HasMaxLength(80);
        builder.Property(x => x.ReceivedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ExpiryDate).HasColumnType("date");
        builder.Property(x => x.OriginalQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitCost).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.Status).HasColumnName("BatchStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasAlternateKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .HasName("AK_InventoryBatches_Batch_Product_Unit");
        builder.HasIndex(x => new { x.ProductId, x.ExpiryDate, x.ReceivedAtUtc });
        builder.HasIndex(x => x.SourcePurchaseReceiptLineId).IsUnique()
            .HasFilter("[SourcePurchaseReceiptLineId] IS NOT NULL");
        builder.HasIndex(x => x.SourceStockTransferReceiptLineId).IsUnique()
            .HasFilter("[SourceStockTransferReceiptLineId] IS NOT NULL");
        builder.HasIndex(x => x.SourceStocktakeVarianceDecisionAllocationId).IsUnique()
            .HasFilter("[SourceStocktakeVarianceDecisionAllocationId] IS NOT NULL");

        builder.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PurchaseReceiptLine>().WithMany()
            .HasForeignKey(x => new { x.SourcePurchaseReceiptLineId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}
