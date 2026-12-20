using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط باركود المنتج ومفتاح الوحدة وفهارس الباركود الفعال.
/// </summary>
public sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ToTable("ProductBarcodes", "catalog", table =>
            table.HasCheckConstraint("CK_ProductBarcodes_BarcodeType_Code", "[BarcodeType] IN (1,2,3,4,5,6,7,8,9)"));
        builder.HasKey(x => x.Id).HasName("PK_ProductBarcodes");
        builder.Property(x => x.Id).HasColumnName("ProductBarcodeId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property(x => x.Value).HasColumnName("BarcodeValue").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Type).HasColumnName("BarcodeType").HasConversion<byte>().IsRequired();
        builder.Property(x => x.ProductUnitId);
        builder.Property(x => x.IsPrimary).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property(x => x.DeactivatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.Value).IsUnique().HasFilter("[IsActive] = 1").HasDatabaseName("UX_ProductBarcodes_ActiveValue");
        builder.HasIndex("ProductId").IsUnique().HasFilter("[IsPrimary] = 1 AND [IsActive] = 1").HasDatabaseName("UX_ProductBarcodes_ActivePrimary");
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey("ProductId", nameof(ProductBarcode.ProductUnitId))
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط تحويل وحدات المنتج المؤرخ ومفاتيح الوحدتين التابعة للمنتج نفسه.
/// </summary>
public sealed class ProductUnitConversionConfiguration : IEntityTypeConfiguration<ProductUnitConversion>
{
    public void Configure(EntityTypeBuilder<ProductUnitConversion> builder)
    {
        builder.ToTable("ProductUnitConversions", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductUnitConversions_ConversionFactor_Positive", "[ConversionFactor] > 0");
            table.HasCheckConstraint("CK_ProductUnitConversions_DifferentUnits", "[FromProductUnitId] <> [ToProductUnitId]");
            table.HasCheckConstraint("CK_ProductUnitConversions_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductUnitConversions");
        builder.Property(x => x.Id).HasColumnName("ProductUnitConversionId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Property(x => x.ConversionFactor).HasPrecision(18, 6).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("ProductId", nameof(ProductUnitConversion.FromProductUnitId), nameof(ProductUnitConversion.ToProductUnitId), nameof(ProductUnitConversion.EffectiveFromUtc))
            .IsUnique().HasDatabaseName("UX_ProductUnitConversions_Product_From_To_EffectiveFrom");
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey("ProductId", nameof(ProductUnitConversion.FromProductUnitId))
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey("ProductId", nameof(ProductUnitConversion.ToProductUnitId))
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط مكونات المنتج المركب ومفاتيح المنتج والوحدة والفترة الفعالة.
/// </summary>
public sealed class CompositeProductComponentConfiguration : IEntityTypeConfiguration<CompositeProductComponent>
{
    public void Configure(EntityTypeBuilder<CompositeProductComponent> builder)
    {
        builder.ToTable("CompositeProductComponents", "catalog", table =>
        {
            table.HasCheckConstraint("CK_CompositeProductComponents_DifferentProducts", "[CompositeProductId] <> [ComponentProductId]");
            table.HasCheckConstraint("CK_CompositeProductComponents_ComponentQuantity_Positive", "[ComponentQuantity] > 0");
            table.HasCheckConstraint("CK_CompositeProductComponents_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.Id).HasName("PK_CompositeProductComponents");
        builder.Property(x => x.Id).HasColumnName("CompositeProductComponentId").ValueGeneratedNever();
        builder.Property<Guid>("CompositeProductId").IsRequired();
        builder.Property(x => x.ComponentQuantity).HasPrecision(18, 3).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("CompositeProductId", nameof(CompositeProductComponent.ComponentProductId), nameof(CompositeProductComponent.ComponentProductUnitId), nameof(CompositeProductComponent.EffectiveFromUtc))
            .IsUnique().HasDatabaseName("UX_CompositeProductComponents_Product_Component_Unit_EffectiveFrom");
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ComponentProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ProductUnit>().WithMany().HasForeignKey(x => new { ProductId = x.ComponentProductId, ProductUnitId = x.ComponentProductUnitId })
            .HasPrincipalKey("ProductId", nameof(ProductUnit.Id)).OnDelete(DeleteBehavior.NoAction);
    }
}
