using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يحدد تخطيط تخزين Product Aggregate في SQL Server، بما يشمل SKU والحقول متعددة اللغات والمراجع ووحدات المنتج وقيود التزامن.
/// </summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", "catalog", table =>
        {
            table.HasCheckConstraint("CK_Products_ProductStatus_Code", "[ProductStatus] IN (1, 2, 3)");
            table.HasCheckConstraint("CK_Products_Description_Pair",
                "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id).HasName("PK_Products");
        builder.Property(x => x.Id).HasColumnName("ProductId").ValueGeneratedNever();
        builder.Property(x => x.Sku).HasColumnName("SKU").HasMaxLength(60)
            .UseCollation("Latin1_General_100_CI_AS").IsRequired();
        builder.HasIndex(x => x.Sku).IsUnique().HasDatabaseName("UX_Products_SKU");

        builder.OwnsOne(x => x.Name, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("NameAr").HasMaxLength(200).IsRequired();
            owned.Property(x => x.English).HasColumnName("NameEn").HasMaxLength(200).IsRequired();
        });
        builder.Navigation(x => x.Name).IsRequired();

        builder.OwnsOne(x => x.Description, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("DescriptionAr").HasMaxLength(2000);
            owned.Property(x => x.English).HasColumnName("DescriptionEn").HasMaxLength(2000);
        });
        builder.Navigation(x => x.Description).IsRequired(false);

        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("UpdatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("UpdatedByUserId");
        builder.Property<DateTime?>("DeactivatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<Guid?>("DeactivatedByUserId");

        builder.Property(x => x.CategoryId).HasColumnName("ProductCategoryId").IsRequired();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(x => x.BrandId);
        builder.HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(x => x.CountryOfOriginId);
        builder.HasOne<Country>().WithMany().HasForeignKey(x => x.CountryOfOriginId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(x => x.RequiresExpiryTracking).IsRequired();
        builder.Property(x => x.Status).HasColumnName("ProductStatus").HasConversion<byte>().IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasMany(x => x.Units).WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation(x => x.Units).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany<ProductBarcode>("_barcodes").WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany<ProductUnitConversion>("_unitConversions").WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany<CompositeProductComponent>("_components").WithOne().HasForeignKey("CompositeProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany<ProductMedia>("_media").WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany<ProductAttribute>("_attributes").WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.HasMany<ProductBranchAvailability>("_branchAvailability").WithOne().HasForeignKey("ProductId").OnDelete(DeleteBehavior.NoAction);
        builder.Navigation("_branchAvailability").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("_barcodes").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("_unitConversions").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("_components").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("_media").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation("_attributes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>
/// يحدد تخطيط تخزين وحدات المنتج التابعة في SQL Server، بما يشمل نوع الوحدة ودقة الكمية وقيود وحدة المخزون الأساسية وتفرّد رمز الوحدة داخل المنتج.
/// </summary>
public sealed class ProductUnitConfiguration : IEntityTypeConfiguration<ProductUnit>
{
    public void Configure(EntityTypeBuilder<ProductUnit> builder)
    {
        builder.ToTable("ProductUnits", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductUnits_QuantityPrecision_Valid", "[QuantityPrecision] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_ProductUnits_UnitKind_Code", "[UnitKind] IN (1, 2, 3, 4, 5)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductUnits");
        builder.Property(x => x.Id).HasColumnName("ProductUnitId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property(x => x.Code).HasColumnName("UnitCode").HasMaxLength(30).IsRequired();
        builder.OwnsOne(x => x.Name, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("UnitNameAr").HasMaxLength(80).IsRequired();
            owned.Property(x => x.English).HasColumnName("UnitNameEn").HasMaxLength(80).IsRequired();
        });
        builder.Navigation(x => x.Name).IsRequired();
        builder.Property(x => x.Kind).HasColumnName("UnitKind").HasConversion<byte>().IsRequired();
        builder.Property(x => x.IsInventoryBaseUnit).IsRequired();
        builder.Property(x => x.IsSellable).IsRequired();
        builder.Property(x => x.IsOpenPackAllowed).IsRequired();
        builder.Property(x => x.IsWeightBased).IsRequired();
        builder.Property(x => x.QuantityPrecision).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("ProductId", nameof(ProductUnit.Code)).IsUnique()
            .HasDatabaseName("UX_ProductUnits_ProductId_UnitCode");
        builder.HasIndex("ProductId").IsUnique().HasFilter("[IsInventoryBaseUnit] = 1")
            .HasDatabaseName("UX_ProductUnits_OneInventoryBaseUnit");
        builder.HasAlternateKey("ProductId", nameof(ProductUnit.Id));
    }
}
