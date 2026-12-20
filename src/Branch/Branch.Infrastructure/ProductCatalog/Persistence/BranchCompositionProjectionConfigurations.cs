using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط تخزين نسخة باركود المنتج المركزية في قاعدة الفرع.
/// </summary>
public sealed class BranchProductBarcodeProjectionConfiguration : IEntityTypeConfiguration<BranchProductBarcodeProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductBarcodeProjection> builder)
    {
        builder.ToTable("ProductBarcodes", "catalog", table =>
            table.HasCheckConstraint("CK_ProductBarcodes_BarcodeType_Code", "[BarcodeType] IN (1,2,3,4,5,6,7,8,9)"));
        builder.HasKey(x => x.ProductBarcodeId).HasName("PK_ProductBarcodes");
        builder.Property(x => x.ProductBarcodeId).ValueGeneratedNever();
        builder.Property(x => x.BarcodeValue).HasMaxLength(64).IsRequired();
        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<Guid>("CreatedByUserId").IsRequired();
        builder.Property<DateTime?>("DeactivatedAtUtc").HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.BarcodeValue).IsUnique().HasFilter("[IsActive] = 1").HasDatabaseName("UX_ProductBarcodes_ActiveValue");
        builder.HasIndex(x => x.ProductId).IsUnique().HasFilter("[IsPrimary] = 1 AND [IsActive] = 1").HasDatabaseName("UX_ProductBarcodes_ActivePrimary");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط مفاتيح وفترات نسخة تحويل وحدات المنتج في الفرع.
/// </summary>
public sealed class BranchProductUnitConversionProjectionConfiguration : IEntityTypeConfiguration<BranchProductUnitConversionProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductUnitConversionProjection> builder)
    {
        builder.ToTable("ProductUnitConversions", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductUnitConversions_ConversionFactor_Positive", "[ConversionFactor] > 0");
            table.HasCheckConstraint("CK_ProductUnitConversions_DifferentUnits", "[FromProductUnitId] <> [ToProductUnitId]");
            table.HasCheckConstraint("CK_ProductUnitConversions_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.ProductUnitConversionId).HasName("PK_ProductUnitConversions");
        builder.Property(x => x.ProductUnitConversionId).ValueGeneratedNever();
        builder.Property(x => x.ConversionFactor).HasPrecision(18, 6);
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.ProductId, x.FromProductUnitId, x.ToProductUnitId, x.EffectiveFromUtc })
            .IsUnique().HasDatabaseName("UX_ProductUnitConversions_Product_From_To_EffectiveFrom");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.FromProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { x.ProductId, x.ToProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يضبط نسخة مكونات المنتج المركب وعلاقة الوحدة بالمنتج المكوّن.
/// </summary>
public sealed class BranchCompositeProductComponentProjectionConfiguration : IEntityTypeConfiguration<BranchCompositeProductComponentProjection>
{
    public void Configure(EntityTypeBuilder<BranchCompositeProductComponentProjection> builder)
    {
        builder.ToTable("CompositeProductComponents", "catalog", table =>
        {
            table.HasCheckConstraint("CK_CompositeProductComponents_DifferentProducts", "[CompositeProductId] <> [ComponentProductId]");
            table.HasCheckConstraint("CK_CompositeProductComponents_ComponentQuantity_Positive", "[ComponentQuantity] > 0");
            table.HasCheckConstraint("CK_CompositeProductComponents_EffectivePeriod_Valid", "[EffectiveToUtc] IS NULL OR [EffectiveToUtc] > [EffectiveFromUtc]");
        });
        builder.HasKey(x => x.CompositeProductComponentId).HasName("PK_CompositeProductComponents");
        builder.Property(x => x.CompositeProductComponentId).ValueGeneratedNever();
        builder.Property(x => x.ComponentQuantity).HasPrecision(18, 3);
        builder.Property(x => x.EffectiveFromUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.EffectiveToUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.CompositeProductId, x.ComponentProductId, x.ComponentProductUnitId, x.EffectiveFromUtc })
            .IsUnique().HasDatabaseName("UX_CompositeProductComponents_Product_Component_Unit_EffectiveFrom");
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.CompositeProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ComponentProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductUnitProjection>().WithMany().HasForeignKey(x => new { ProductId = x.ComponentProductId, ProductUnitId = x.ComponentProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.ProductUnitId }).OnDelete(DeleteBehavior.NoAction);
    }
}
