using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.InventoryMovements.Persistence;

/// <summary>
/// يضبط أطوال حركة المخزون ويمنع تكرار العملية نفسها أو عكس الحركة أكثر من مرة.
/// </summary>
public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.Property(x => x.MovementNumber).HasMaxLength(50);
        builder.Property(x => x.SourceTransactionType).HasMaxLength(80);
        builder.Property(x => x.ReasonCode).HasMaxLength(50);
        builder.Property(x => x.ReasonDescription).HasMaxLength(500);
        builder.HasOne<InventoryMovement>().WithMany().HasForeignKey(x => x.ReversesInventoryMovementId);
        builder.HasIndex(x => x.ReversesInventoryMovementId).IsUnique();
        // A repeated operation cannot change the stock twice (TD-05, section 4.3).
        builder.HasIndex(x => x.OperationId).IsUnique();
    }
}

/// <summary>
/// يضبط علاقات بند الحركة بالدفعة والموقعين وتفرّد قرار فرق الجرد.
/// </summary>
public sealed class InventoryMovementLineConfiguration : IEntityTypeConfiguration<InventoryMovementLine>
{
    public void Configure(EntityTypeBuilder<InventoryMovementLine> builder)
    {
        // Costs keep six decimals, because one piece of a box rarely has a round cost. The value of a line is exact.
        builder.Property(x => x.UnitCostSnapshot).HasPrecision(18, 6);
        builder.Property(x => x.LineValue).HasPrecision(28, 9);
        builder.HasIndex(x => x.ProductId);
        builder.HasIndex(x => x.SourceStocktakeVarianceDecisionAllocationId).IsUnique();
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId });
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.SourceLocationId);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.DestinationLocationId);
    }
}
