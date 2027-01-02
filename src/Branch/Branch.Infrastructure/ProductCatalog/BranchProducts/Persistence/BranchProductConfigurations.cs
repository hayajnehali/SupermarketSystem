using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Branch.Infrastructure.ProductCatalog.BranchProducts.Persistence;

/// <summary>
/// يضبط أطوال المنتج بحدود المركز ويمنع تكراره في الفرع.
/// </summary>
public sealed class BranchProductConfiguration : IEntityTypeConfiguration<BranchProduct>
{
    public void Configure(EntityTypeBuilder<BranchProduct> builder)
    {
        builder.Property(x => x.Sku).HasMaxLength(60);
        builder.ComplexProperty(x => x.Name).HasMaxLength(200);
        builder.HasIndex(x => x.ProductId).IsUnique();
        // Lists are in the order of the SKU. Sorting all products would need much memory, and a small server makes the query
        // wait up to 25 seconds for it (BRC-30).
        builder.HasIndex(x => x.Sku);
    }
}

/// <summary>
/// يضبط أطوال وحدة المنتج ويمنع تكرارها فيه.
/// </summary>
public sealed class BranchProductUnitConfiguration : IEntityTypeConfiguration<BranchProductUnit>
{
    public void Configure(EntityTypeBuilder<BranchProductUnit> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(30);
        builder.ComplexProperty(x => x.Name).HasMaxLength(80);
        builder.HasIndex(x => new { x.BranchProductId, x.ProductUnitId }).IsUnique();
    }
}

/// <summary>
/// يضبط طول الباركود وفهرس القراءة به.
/// </summary>
public sealed class BranchProductBarcodeConfiguration : IEntityTypeConfiguration<BranchProductBarcode>
{
    public void Configure(EntityTypeBuilder<BranchProductBarcode> builder)
    {
        builder.Property(x => x.Value).HasMaxLength(64);
        // Not unique: Central guarantees one active owner, and a barcode that moves to another product must not stop a page.
        builder.HasIndex(x => x.Value);
    }
}

/// <summary>
/// يضبط دقة معامل التحويل بدقة المركز.
/// </summary>
public sealed class BranchProductUnitConversionConfiguration : IEntityTypeConfiguration<BranchProductUnitConversion>
{
    public void Configure(EntityTypeBuilder<BranchProductUnitConversion> builder)
        => builder.Property(x => x.ConversionFactor).HasPrecision(18, 6);
}
