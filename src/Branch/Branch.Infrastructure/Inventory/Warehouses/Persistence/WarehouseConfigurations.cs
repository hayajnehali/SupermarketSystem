using Branch.Domain.Inventory.Warehouses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Warehouses.Persistence;

/// <summary>
/// يضبط أطوال المستودع وتفرّد رمزه داخل قاعدة بيانات الفرع.
/// </summary>
public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(30);
        builder.Property(x => x.Name).HasMaxLength(120);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.IsDefault).IsUnique()
            .HasFilter($"[{nameof(Warehouse.IsDefault)}] = 1 AND [{nameof(Warehouse.IsActive)}] = 1");
    }
}

/// <summary>
/// يضبط أطوال موقع التخزين وتفرّد رمزه داخل المستودع وعلاقته بالموقع الأب.
/// </summary>
public sealed class WarehouseLocationConfiguration : IEntityTypeConfiguration<WarehouseLocation>
{
    public void Configure(EntityTypeBuilder<WarehouseLocation> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(40);
        builder.Property(x => x.Name).HasMaxLength(120);
        builder.HasIndex(x => new { x.WarehouseId, x.Code }).IsUnique();
        builder.HasOne<WarehouseLocation>().WithMany().HasForeignKey(x => x.ParentLocationId);
    }
}
