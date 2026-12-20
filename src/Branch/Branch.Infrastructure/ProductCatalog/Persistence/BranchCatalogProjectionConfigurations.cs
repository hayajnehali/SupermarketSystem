using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط نسخة المنتج المركزية وحقولها المترجمة وروابط تصنيفها ومرجعها التجاري.
/// </summary>
public sealed class BranchProductProjectionConfiguration : IEntityTypeConfiguration<BranchProductProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductProjection> builder)
    {
        builder.ToTable("Products", "catalog", table =>
        {
            table.HasCheckConstraint("CK_Products_ProductStatus_Code", "[ProductStatus] IN (1, 2, 3)");
            table.HasCheckConstraint("CK_Products_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.ProductId).HasName("PK_Products");
        builder.Property(x => x.ProductId).ValueGeneratedNever();
        builder.Property(x => x.SKU).HasMaxLength(60).UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DescriptionAr).HasMaxLength(2000);
        builder.Property(x => x.DescriptionEn).HasMaxLength(2000);
        builder.Property(x => x.ProductCategoryId).IsRequired();
        builder.Property(x => x.BrandId);
        builder.Property(x => x.CountryOfOriginId);
        builder.Property(x => x.ProductStatus).IsRequired();
        builder.Property(x => x.RequiresExpiryTracking).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("UpdatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("UpdatedByUserId");
        builder.Property<DateTime?>("DeactivatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("DeactivatedByUserId");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.SKU).IsUnique().HasDatabaseName("UX_Products_SKU");
        builder.HasOne<BranchProductCategoryProjection>().WithMany().HasForeignKey(x => x.ProductCategoryId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchBrandProjection>().WithMany().HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchCountryProjection>().WithMany().HasForeignKey(x => x.CountryOfOriginId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط نسخة تصنيف المنتج وعلاقة الأب الاختيارية والرمز الفريد.
/// </summary>
public sealed class BranchProductCategoryProjectionConfiguration : IEntityTypeConfiguration<BranchProductCategoryProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductCategoryProjection> builder)
    {
        builder.ToTable("ProductCategories", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductCategories_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_ProductCategories_DifferentParent",
                "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [ProductCategoryId]");
            table.HasCheckConstraint("CK_ProductCategories_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.ProductCategoryId).HasName("PK_ProductCategories");
        builder.Property(x => x.ProductCategoryId).ValueGeneratedNever();
        builder.Property(x => x.ParentCategoryId);
        builder.Property(x => x.CategoryCode).HasMaxLength(50)
            .UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.DescriptionAr).HasMaxLength(500);
        builder.Property(x => x.DescriptionEn).HasMaxLength(500);
        builder.Property(x => x.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("UpdatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("UpdatedByUserId");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.CategoryCode).IsUnique().HasDatabaseName("UX_ProductCategories_CategoryCode");
        builder.HasOne<BranchProductCategoryProjection>().WithMany().HasForeignKey(x => x.ParentCategoryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط نسخة وحدة المنتج ومفتاح المنتج المركب وفهارس رمز الوحدة ووحدة المخزون الأساسية.
/// </summary>
public sealed class BranchProductUnitProjectionConfiguration : IEntityTypeConfiguration<BranchProductUnitProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductUnitProjection> builder)
    {
        builder.ToTable("ProductUnits", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductUnits_QuantityPrecision_Valid", "[QuantityPrecision] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_ProductUnits_UnitKind_Code", "[UnitKind] IN (1, 2, 3, 4, 5)");
        });
        builder.HasKey(x => x.ProductUnitId).HasName("PK_ProductUnits");
        builder.Property(x => x.ProductUnitId).ValueGeneratedNever();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.UnitCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.UnitNameAr).HasMaxLength(80).IsRequired();
        builder.Property(x => x.UnitNameEn).HasMaxLength(80).IsRequired();
        builder.Property(x => x.UnitKind).IsRequired();
        builder.Property(x => x.IsInventoryBaseUnit).IsRequired();
        builder.Property(x => x.IsSellable).IsRequired();
        builder.Property(x => x.IsOpenPackAllowed).IsRequired();
        builder.Property(x => x.IsWeightBased).IsRequired();
        builder.Property(x => x.QuantityPrecision).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasAlternateKey(x => new { x.ProductId, x.ProductUnitId });
        builder.HasIndex(x => new { x.ProductId, x.UnitCode }).IsUnique()
            .HasDatabaseName("UX_ProductUnits_ProductId_UnitCode");
        builder.HasIndex(x => x.ProductId).IsUnique().HasFilter("[IsInventoryBaseUnit] = 1")
            .HasDatabaseName("UX_ProductUnits_OneInventoryBaseUnit");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط نسخة العلامة التجارية ورمزها الفريد والاسمين والوصفين الاختياريين.
/// </summary>
public sealed class BranchBrandProjectionConfiguration : IEntityTypeConfiguration<BranchBrandProjection>
{
    public void Configure(EntityTypeBuilder<BranchBrandProjection> builder)
    {
        builder.ToTable("Brands", "catalog", table =>
            table.HasCheckConstraint("CK_Brands_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)"));
        builder.HasKey(x => x.BrandId).HasName("PK_Brands");
        builder.Property(x => x.BrandId).ValueGeneratedNever();
        builder.Property(x => x.BrandCode).HasMaxLength(50).UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(150).IsRequired();
        builder.Property(x => x.DescriptionAr).HasMaxLength(500);
        builder.Property(x => x.DescriptionEn).HasMaxLength(500);
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.BrandCode).IsUnique().HasDatabaseName("UX_Brands_BrandCode");
    }
}

/// <summary>
/// يضبط نسخة الدولة ورمز ISO الثابت والاسمين المحليين.
/// </summary>
public sealed class BranchCountryProjectionConfiguration : IEntityTypeConfiguration<BranchCountryProjection>
{
    public void Configure(EntityTypeBuilder<BranchCountryProjection> builder)
    {
        builder.ToTable("Countries", "catalog");
        builder.HasKey(x => x.CountryId).HasName("PK_Countries");
        builder.Property(x => x.CountryId).ValueGeneratedNever();
        builder.Property(x => x.CountryCode).HasColumnType("char(2)").IsUnicode(false).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.HasIndex(x => x.CountryCode).IsUnique().HasDatabaseName("UX_Countries_CountryCode");
    }
}
