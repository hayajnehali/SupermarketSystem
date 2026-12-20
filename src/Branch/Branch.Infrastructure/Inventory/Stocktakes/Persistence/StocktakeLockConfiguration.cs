using Branch.Domain.Inventory.Stocktakes;
using Branch.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Inventory.Stocktakes.Persistence;

/// <summary>
/// يضبط قفل الجرد المحلي ويربطه بمنتج الكتالوج المحلي فقط؛ معرّفا الجرد وسطر النطاق معرّفان مركزيان بلا علاقة عبر قواعد البيانات.
/// </summary>
public sealed class StocktakeLockConfiguration : IEntityTypeConfiguration<StocktakeLock>
{
    public void Configure(EntityTypeBuilder<StocktakeLock> builder)
    {
        builder.ToTable("StocktakeLocks", "inventory");
        builder.HasKey(x => x.Id).HasName("PK_StocktakeLocks");
        builder.Property(x => x.Id).HasColumnName("StocktakeLockId").ValueGeneratedNever();
        builder.Property(x => x.LockedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ReleasedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.Ignore(x => x.IsActive);
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
