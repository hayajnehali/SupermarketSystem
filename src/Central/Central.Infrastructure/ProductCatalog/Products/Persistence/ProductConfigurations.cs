using Central.Domain.ProductCatalog.Brands;
using Central.Domain.ProductCatalog.Countries;
using Central.Domain.ProductCatalog.ProductAttributeDefinitions;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Domain.ProductCatalog.Products;
using Central.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.ProductCatalog.Products.Persistence;

/// <summary>
/// يضبط أطوال المنتج وتفرّد SKU دون حساسية لحالة الأحرف وعلاقاته بالتصنيف والعلامة وبلد المنشأ.
/// </summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(x => x.Sku).HasMaxLength(60).UseCollation(CatalogCollations.CaseInsensitive);
        builder.ComplexProperty(x => x.Name).HasMaxLength(200);
        builder.ComplexProperty(x => x.Description!).HasMaxLength(2000);
        builder.HasIndex(x => x.Sku).IsUnique();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryId);
        builder.HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId);
        builder.HasOne<Country>().WithMany().HasForeignKey(x => x.CountryOfOriginId);
        builder.HasMany(x => x.Components).WithOne().HasForeignKey(x => x.CompositeProductId);
    }
}

/// <summary>
/// يضبط أطوال وحدة المنتج وتفرّد رمزها داخل المنتج الواحد.
/// </summary>
public sealed class ProductUnitConfiguration : IEntityTypeConfiguration<ProductUnit>
{
    public void Configure(EntityTypeBuilder<ProductUnit> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(30);
        builder.ComplexProperty(x => x.Name).HasMaxLength(80);
        builder.HasIndex(x => new { x.ProductId, x.Code }).IsUnique();
        builder.HasIndex(x => x.ProductId).IsUnique()
            .HasFilter($"[{nameof(ProductUnit.IsInventoryBaseUnit)}] = 1");
    }
}

/// <summary>
/// يضبط طول الباركود ويضمن أن وحدته تتبع المنتج نفسه.
/// </summary>
public sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.Property(x => x.Value).HasMaxLength(64);
        builder.HasIndex(x => x.Value).IsUnique()
            .HasFilter($"[{nameof(ProductBarcode.IsActive)}] = 1");
        builder.HasIndex(x => x.ProductId).IsUnique()
            .HasFilter($"[{nameof(ProductBarcode.IsPrimary)}] = 1 AND [{nameof(ProductBarcode.IsActive)}] = 1");
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضبط دقة معامل التحويل وتفرّد فترته ويضمن أن الوحدتين تتبعان المنتج نفسه.
/// </summary>
public sealed class ProductUnitConversionConfiguration : IEntityTypeConfiguration<ProductUnitConversion>
{
    public void Configure(EntityTypeBuilder<ProductUnitConversion> builder)
    {
        builder.Property(x => x.ConversionFactor).HasPrecision(18, 6);
        builder.HasIndex(x => new { x.ProductId, x.FromProductUnitId, x.ToProductUnitId, x.EffectiveFromUtc }).IsUnique();
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.FromProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ToProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضبط تفرّد فترة مكوّن المنتج المركب ويضمن أن وحدة المكوّن تتبع منتجه.
/// </summary>
public sealed class CompositeProductComponentConfiguration : IEntityTypeConfiguration<CompositeProductComponent>
{
    public void Configure(EntityTypeBuilder<CompositeProductComponent> builder)
    {
        builder.HasIndex(x => new { x.CompositeProductId, x.ComponentProductId, x.ComponentProductUnitId, x.EffectiveFromUtc }).IsUnique();
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ComponentProductId, x.ComponentProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضبط قيمة خاصية المنتج وعدم تكرار التعريف نفسه للمنتج الواحد.
/// </summary>
public sealed class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
    {
        builder.ComplexProperty(x => x.Value, value =>
        {
            value.Property(x => x.Number).HasPrecision(18, 6);
            value.ComplexProperty(x => x.Text!).HasMaxLength(2000);
        });
        builder.HasIndex(x => new { x.ProductId, x.ProductAttributeDefinitionId }).IsUnique();
        builder.HasOne<ProductAttributeDefinition>().WithMany().HasForeignKey(x => x.ProductAttributeDefinitionId);
    }
}

/// <summary>
/// يضبط تفرّد بداية فترة إتاحة المنتج للفرع.
/// </summary>
public sealed class ProductBranchAvailabilityConfiguration : IEntityTypeConfiguration<ProductBranchAvailability>
{
    public void Configure(EntityTypeBuilder<ProductBranchAvailability> builder)
        => builder.HasIndex(x => new { x.ProductId, x.BranchId, x.EffectiveFromUtc }).IsUnique();
}

/// <summary>
/// يضبط أطوال وسائط المنتج وتخزين بصمة SHA-256 بطول ثابت ومقارنتها حسب المحتوى.
/// </summary>
public sealed class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> builder)
    {
        builder.Property(x => x.StorageKey).HasMaxLength(500);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.ComplexProperty(x => x.AltText!).HasMaxLength(300);
        builder.HasIndex(x => x.ProductId, "UX_ProductMedia_ActivePrimary").IsUnique()
            .HasFilter($"[{nameof(ProductMedia.IsPrimary)}] = 1 AND [{nameof(ProductMedia.IsActive)}] = 1");
        builder.Property(x => x.Sha256Hash)
            .HasConversion(
                hash => hash.ToArray(),
                bytes => new ReadOnlyMemory<byte>(bytes),
                new ValueComparer<ReadOnlyMemory<byte>>(
                    (left, right) => HashEquals(left, right),
                    hash => HashCodeOf(hash)))
            .HasMaxLength(32)
            .IsFixedLength();
    }

    private static bool HashEquals(ReadOnlyMemory<byte> left, ReadOnlyMemory<byte> right)
        => left.Span.SequenceEqual(right.Span);

    private static int HashCodeOf(ReadOnlyMemory<byte> value)
    {
        var hashCode = new HashCode();
        hashCode.AddBytes(value.Span);
        return hashCode.ToHashCode();
    }
}
