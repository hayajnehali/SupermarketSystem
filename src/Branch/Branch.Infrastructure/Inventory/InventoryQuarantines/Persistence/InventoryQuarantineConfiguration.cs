using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.InventoryQuarantines;
using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.InventoryQuarantines.Persistence;

/// <summary>
/// يضبط طول وصف سبب العزل وعلاقته بالدفعة والموقع.
/// </summary>
public sealed class InventoryQuarantineConfiguration : IEntityTypeConfiguration<InventoryQuarantine>
{
    public void Configure(EntityTypeBuilder<InventoryQuarantine> builder)
    {
        builder.Property(x => x.ReasonDescription).HasMaxLength(500);
        builder.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.InventoryBatchId);
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.WarehouseLocationId);
    }
}
