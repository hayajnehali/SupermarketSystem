using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Procurement.Suppliers.Persistence;

/// <summary>
/// يضبط أطوال المورد وتفرّد رمزه مع مراعاة حالة الأحرف كما أدخله المستخدم.
/// </summary>
public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    private const string CaseSensitiveCollation = "Latin1_General_100_BIN2";

    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.Property(x => x.SupplierCode).HasMaxLength(40).UseCollation(CaseSensitiveCollation);
        builder.Property(x => x.LegalName).HasMaxLength(200);
        builder.Property(x => x.ContactEmail).HasMaxLength(254);
        builder.Property(x => x.ContactPhone).HasMaxLength(32);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.SuspensionReason).HasMaxLength(500);
        builder.HasIndex(x => x.SupplierCode).IsUnique();
    }
}

/// <summary>
/// يضبط أطوال جهة اتصال المورد وفهرس البحث عن الجهات النشطة.
/// </summary>
public sealed class SupplierContactConfiguration : IEntityTypeConfiguration<SupplierContact>
{
    public void Configure(EntityTypeBuilder<SupplierContact> builder)
    {
        builder.Property(x => x.ContactName).HasMaxLength(150);
        builder.Property(x => x.Position).HasMaxLength(100);
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.HasIndex(x => new { x.SupplierId, x.IsActive });
    }
}

/// <summary>
/// يضبط علاقة شروط المورد بالمنتج وفهرس فتراتها.
/// </summary>
public sealed class SupplierProductTermsConfiguration : IEntityTypeConfiguration<SupplierProductTerms>
{
    public void Configure(EntityTypeBuilder<SupplierProductTerms> builder)
    {
        builder.HasIndex(x => new { x.SupplierId, x.ProductId, x.EffectiveFromUtc });
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId);
    }
}

/// <summary>
/// يضبط عملة سعر المورد وتفرّد فترته ويضمن أن الوحدة تتبع المنتج.
/// </summary>
public sealed class SupplierProductPriceConfiguration : IEntityTypeConfiguration<SupplierProductPrice>
{
    public void Configure(EntityTypeBuilder<SupplierProductPrice> builder)
    {
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => new { x.SupplierId, x.ProductId, x.ProductUnitId, x.EffectiveFromUtc }).IsUnique();
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضبط أطوال معرّفات المنتج لدى المورد وتفرّدها ضمن المورد وعلاقتها بالمنتج ووحدته الاختيارية.
/// </summary>
public sealed class SupplierProductIdentifierConfiguration : IEntityTypeConfiguration<SupplierProductIdentifier>
{
    public void Configure(EntityTypeBuilder<SupplierProductIdentifier> builder)
    {
        builder.Property(x => x.SupplierProductCode).HasMaxLength(80);
        builder.Property(x => x.SupplierBarcode).HasMaxLength(64);
        builder.HasIndex(x => new { x.SupplierId, x.SupplierProductCode }).IsUnique();
        builder.HasIndex(x => new { x.SupplierId, x.SupplierBarcode }).IsUnique();
        builder.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId);
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}

/// <summary>
/// يضبط أطوال شروط الإرجاع وتفرّد إصدارها وترتيب أحدث فتراتها.
/// </summary>
public sealed class SupplierReturnTermsConfiguration : IEntityTypeConfiguration<SupplierReturnTerms>
{
    public void Configure(EntityTypeBuilder<SupplierReturnTerms> builder)
    {
        builder.Property(x => x.GoodsConditionRequirements).HasMaxLength(1000);
        builder.Property(x => x.PackagingRequirements).HasMaxLength(1000);
        builder.Property(x => x.ExpiryRequirements).HasMaxLength(1000);
        builder.HasIndex(x => new { x.SupplierId, x.Version }).IsUnique();
        builder.HasIndex(x => new { x.SupplierId, x.EffectiveFromUtc }).IsDescending(false, true);
    }
}
