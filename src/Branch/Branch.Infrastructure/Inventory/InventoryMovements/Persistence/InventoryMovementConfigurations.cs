using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.InventoryMovements.Persistence;

/// <summary>
/// يضبط أطوال حركة المخزون ويمنع عكس الحركة نفسها أكثر من مرة.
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
    }
}

/// <summary>
/// يضبط علاقات بند الحركة بالدفعة والموقعين وتفرّد قرار فرق الجرد.
/// </summary>
public sealed class InventoryMovementLineConfiguration : IEntityTypeConfiguration<InventoryMovementLine>
{
    public void Configure(EntityTypeBuilder<InventoryMovementLine> builder)
    {
        builder.HasIndex(x => x.SourceStocktakeVarianceDecisionAllocationId).IsUnique();
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId });
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.SourceLocationId);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.DestinationLocationId);
    }
}
