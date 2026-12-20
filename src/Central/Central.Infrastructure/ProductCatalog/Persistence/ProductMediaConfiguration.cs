using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط تخزين بيانات الوسائط المعتمدة، ويترك وقت التعطيل لسجل تغييرات الأعمال.
/// </summary>
public sealed class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> builder)
    {
        builder.ToTable("ProductMedia", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductMedia_MediaType_Code", "[MediaType] IN (1)");
            table.HasCheckConstraint("CK_ProductMedia_SizeBytes_Positive", "[SizeBytes] > 0");
            table.HasCheckConstraint("CK_ProductMedia_AltText_Pair", "([AltTextAr] IS NULL AND [AltTextEn] IS NULL) OR ([AltTextAr] IS NOT NULL AND [AltTextEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductMedia");
        builder.Property(x => x.Id).HasColumnName("ProductMediaId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.MediaType).HasConversion<byte>().IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property<byte[]>("_sha256Hash").HasColumnName("Sha256Hash").HasColumnType("binary(32)").IsRequired();
        builder.Ignore(x => x.Sha256Hash);
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.OwnsOne(x => x.AltText, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("AltTextAr").HasMaxLength(300);
            owned.Property(x => x.English).HasColumnName("AltTextEn").HasMaxLength(300);
        });
        builder.Navigation(x => x.AltText).IsRequired(false);
        builder.Ignore(x => x.DeactivatedAtUtc);
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("ProductId").IsUnique().HasFilter("[IsPrimary] = 1 AND [IsActive] = 1");
    }
}
