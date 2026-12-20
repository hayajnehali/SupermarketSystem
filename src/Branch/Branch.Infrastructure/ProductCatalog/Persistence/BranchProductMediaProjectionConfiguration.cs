using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط تخزين بيانات وسائط المنتج المركزية المعتمدة في قاعدة الفرع.
/// </summary>
public sealed class BranchProductMediaProjectionConfiguration : IEntityTypeConfiguration<BranchProductMediaProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductMediaProjection> builder)
    {
        builder.ToTable("ProductMedia", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductMedia_MediaType_Code", "[MediaType] IN (1)");
            table.HasCheckConstraint("CK_ProductMedia_SizeBytes_Positive", "[SizeBytes] > 0");
            table.HasCheckConstraint("CK_ProductMedia_AltText_Pair", "([AltTextAr] IS NULL AND [AltTextEn] IS NULL) OR ([AltTextAr] IS NOT NULL AND [AltTextEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.ProductMediaId).HasName("PK_ProductMedia");
        builder.Property(x => x.ProductMediaId).ValueGeneratedNever();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Sha256Hash).HasColumnType("binary(32)").IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.Property(x => x.AltTextAr).HasMaxLength(300);
        builder.Property(x => x.AltTextEn).HasMaxLength(300);
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.ProductId).IsUnique().HasFilter("[IsPrimary] = 1 AND [IsActive] = 1");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}
