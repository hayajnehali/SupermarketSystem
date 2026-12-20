using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط نسخة الإتاحة المحلية ويربطها بالمنتج المحلي.
/// </summary>
public sealed class BranchProductAvailabilityProjectionConfiguration : IEntityTypeConfiguration<BranchProductAvailabilityProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductAvailabilityProjection> builder)
    {
        builder.ToTable("ProductBranchAvailability", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductBranchAvailability_AvailabilityStatus_Code", "[AvailabilityStatus] IN (1,2)");
            table.HasCheckConstraint("CK_ProductBranchAvailability_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.ProductBranchAvailabilityId).HasName("PK_ProductBranchAvailability");
        builder.Property(x => x.ProductBranchAvailabilityId).ValueGeneratedNever();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.ProductId, x.BranchId, x.EffectiveFromUtc }).IsUnique();
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}
