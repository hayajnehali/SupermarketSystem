using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Procurement.PurchaseReceipts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.InventoryBatches.Persistence;

/// <summary>
/// يضبط دفعة المخزون وتفرّد مصدرها وعلاقتها بالمستودع وبند الاستلام للمنتج والوحدة نفسيهما.
/// </summary>
public sealed class InventoryBatchConfiguration : IEntityTypeConfiguration<InventoryBatch>
{
    public void Configure(EntityTypeBuilder<InventoryBatch> builder)
    {
        builder.Property(x => x.BatchCode).HasMaxLength(80);
        builder.Property(x => x.UnitCost).HasPrecision(18, 6);
        builder.HasIndex(x => new { x.ProductId, x.ExpiryDate, x.ReceivedAtUtc });
        builder.HasIndex(x => x.SourcePurchaseReceiptLineId).IsUnique();
        builder.HasIndex(x => x.SourceStockTransferReceiptLineId).IsUnique();
        builder.HasIndex(x => x.SourceStocktakeVarianceDecisionAllocationId).IsUnique();
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        builder.HasOne<PurchaseReceiptLine>().WithMany()
            .HasForeignKey(x => new { x.SourcePurchaseReceiptLineId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId });
    }
}
