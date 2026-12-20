using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Stock.Persistence;

/// <summary>
/// يضبط سطر أثر الحركة ومراجع الدفعة والموقع وقيد الكمية ومصدر تسوية الجرد.
/// </summary>
public sealed class InventoryMovementLineConfiguration : IEntityTypeConfiguration<InventoryMovementLine>
{
    public void Configure(EntityTypeBuilder<InventoryMovementLine> builder)
    {
        builder.ToTable("InventoryMovementLines", "inventory", table =>
            table.HasCheckConstraint("CK_InventoryMovementLines_Quantity_Positive", "[Quantity] > 0"));

        builder.HasKey(x => x.Id).HasName("PK_InventoryMovementLines");
        builder.Property(x => x.Id).HasColumnName("InventoryMovementLineId").ValueGeneratedNever();
        builder.Property<Guid>("InventoryMovementId").IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductUnitId).IsRequired();
        builder.Property(x => x.InventoryBatchId).IsRequired();
        builder.Property(x => x.SourceLocationId);
        builder.Property(x => x.DestinationLocationId);
        builder.Property(x => x.Quantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.UnitCostSnapshot).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.LineValue).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.SourceStocktakeVarianceDecisionAllocationId);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.SourceStocktakeVarianceDecisionAllocationId).IsUnique()
            .HasFilter("[SourceStocktakeVarianceDecisionAllocationId] IS NOT NULL");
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
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.SourceLocationId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.DestinationLocationId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
