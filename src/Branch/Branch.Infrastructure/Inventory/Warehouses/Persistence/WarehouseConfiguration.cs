using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Warehouses.Persistence;

/// <summary>
/// يضبط تخزين مجمّع المستودع وفهرس المستودع الافتراضي النشط وعلاقته بمواقعه.
/// </summary>
public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses", "inventory");
        builder.HasKey(x => x.Id).HasName("PK_Warehouses");
        builder.Property(x => x.Id).HasColumnName("WarehouseId").ValueGeneratedNever();
        builder.Property(x => x.Code).HasColumnName("WarehouseCode").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.IsDefault).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UX_Warehouses_WarehouseCode");
        builder.HasIndex(x => x.IsDefault).IsUnique()
            .HasFilter("[IsDefault] = 1 AND [IsActive] = 1")
            .HasDatabaseName("UX_Warehouses_OneActiveDefault");

        builder.HasMany(x => x.Locations).WithOne().HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Locations).HasField("_locations")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
