using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Warehouses.Persistence;

/// <summary>
/// يضبط تخزين موقع المستودع وقيوده وعلاقته الهرمية الاختيارية.
/// </summary>
public sealed class WarehouseLocationConfiguration : IEntityTypeConfiguration<WarehouseLocation>
{
    public void Configure(EntityTypeBuilder<WarehouseLocation> builder)
    {
        builder.ToTable("WarehouseLocations", "inventory", table =>
            table.HasCheckConstraint(
                "CK_WarehouseLocations_LocationType_Code",
                "[LocationType] IN (1, 2, 3, 4)"));

        builder.HasKey(x => x.Id).HasName("PK_WarehouseLocations");
        builder.Property(x => x.Id).HasColumnName("WarehouseLocationId").ValueGeneratedNever();
        builder.Property(x => x.WarehouseId).IsRequired();
        builder.Property(x => x.ParentLocationId);
        builder.Property(x => x.Code).HasColumnName("LocationCode").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Type).HasColumnName("LocationType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.IsSellableLocation).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.WarehouseId, x.Code }).IsUnique()
            .HasDatabaseName("UX_WarehouseLocations_WarehouseId_LocationCode");
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.ParentLocationId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
