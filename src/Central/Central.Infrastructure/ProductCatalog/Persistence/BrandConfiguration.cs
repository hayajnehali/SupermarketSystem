using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يحدد تخطيط تخزين Brand Aggregate في SQL Server، بما يشمل المفتاح والرمز الفريد والاسم متعدد اللغات وحقول التدقيق والتزامن.
/// </summary>
public sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands", "catalog", table =>
            table.HasCheckConstraint("CK_Brands_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)"));
        builder.HasKey(x => x.Id).HasName("PK_Brands");
        builder.Property(x => x.Id).HasColumnName("BrandId").ValueGeneratedNever();
        builder.Property(x => x.BrandCode).HasMaxLength(50)
            .UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.HasIndex(x => x.BrandCode).IsUnique().HasDatabaseName("UX_Brands_BrandCode");
        builder.OwnsOne(x => x.Name, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("NameAr").HasMaxLength(150).IsRequired();
            owned.Property(x => x.English).HasColumnName("NameEn").HasMaxLength(150).IsRequired();
        });
        builder.Navigation(x => x.Name).IsRequired();
        builder.OwnsOne(x => x.Description, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("DescriptionAr").HasMaxLength(500);
            owned.Property(x => x.English).HasColumnName("DescriptionEn").HasMaxLength(500);
        });
        builder.Navigation(x => x.Description).IsRequired(false);
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
    }
}
