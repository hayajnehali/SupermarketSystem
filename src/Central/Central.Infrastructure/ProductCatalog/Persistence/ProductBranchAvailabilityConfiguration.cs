using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط فترات إتاحة المنتج للفروع التابعة للكتالوج المركزي.
/// </summary>
public sealed class ProductBranchAvailabilityConfiguration : IEntityTypeConfiguration<ProductBranchAvailability>
{
    public void Configure(EntityTypeBuilder<ProductBranchAvailability> builder)
    {
        builder.ToTable("ProductBranchAvailability", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductBranchAvailability_AvailabilityStatus_Code", "[AvailabilityStatus] IN (1,2)");
            table.HasCheckConstraint("CK_ProductBranchAvailability_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductBranchAvailability");
        builder.Property(x => x.Id).HasColumnName("ProductBranchAvailabilityId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property(x => x.Status).HasColumnName("AvailabilityStatus").HasConversion<byte>().IsRequired();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("ProductId", nameof(ProductBranchAvailability.BranchId), nameof(ProductBranchAvailability.EffectiveFromUtc)).IsUnique();
    }
}
