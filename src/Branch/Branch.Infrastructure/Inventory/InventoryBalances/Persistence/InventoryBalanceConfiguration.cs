using Branch.Domain.Inventory.InventoryBalances;
using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.InventoryBalances.Persistence;

/// <summary>
/// يضمن رصيداً واحداً لكل منتج ووحدة وموقع ودفعة، وأن الدفعة تخص المنتج والوحدة نفسيهما.
/// </summary>
public sealed class InventoryBalanceConfiguration : IEntityTypeConfiguration<InventoryBalance>
{
    public void Configure(EntityTypeBuilder<InventoryBalance> builder)
    {
        builder.HasIndex(x => new { x.ProductId, x.ProductUnitId, x.WarehouseLocationId, x.InventoryBatchId }).IsUnique();
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId);
        builder.HasOne<InventoryBatch>().WithMany()
            .HasForeignKey(x => new { x.InventoryBatchId, x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.Id, x.ProductId, x.ProductUnitId });
    }
}
