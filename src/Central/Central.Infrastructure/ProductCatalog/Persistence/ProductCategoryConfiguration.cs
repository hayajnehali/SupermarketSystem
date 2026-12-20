using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يحدد تخطيط تخزين ProductCategory Aggregate في SQL Server، بما يشمل العلاقة الهرمية والرمز الفريد والحقول متعددة اللغات وقيود سلامة البيانات.
/// </summary>
public sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.ToTable("ProductCategories", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductCategories_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_ProductCategories_DifferentParent",
                "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [ProductCategoryId]");
            table.HasCheckConstraint("CK_ProductCategories_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductCategories");
        builder.Property(x => x.Id).HasColumnName("ProductCategoryId").ValueGeneratedNever();
        builder.Property(x => x.ParentCategoryId);
        builder.Property(x => x.CategoryCode).HasMaxLength(50)
            .UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.HasIndex(x => x.CategoryCode).IsUnique().HasDatabaseName("UX_ProductCategories_CategoryCode");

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

        builder.Property(x => x.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("UpdatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("UpdatedByUserId");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ParentCategoryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
