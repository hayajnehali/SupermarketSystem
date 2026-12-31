using Central.Domain.Pricing.PriceVersions;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Pricing.PriceVersions.Persistence;

/// <summary>
/// يضمن تفرّد رقم النشر، ويحذف أسعار المسودة عند استبدالها.
/// </summary>
public sealed class PriceVersionConfiguration : IEntityTypeConfiguration<PriceVersion>
{
    public void Configure(EntityTypeBuilder<PriceVersion> builder)
    {
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.VersionNumber).IsUnique();
        // Replacing the prices of a draft deletes the old rows (TD-55); approved prices never change.
        builder.HasMany(x => x.Prices).WithOne().HasForeignKey(x => x.PriceVersionId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

/// <summary>
/// يمنع تكرار الوحدة في القائمة ويضمن أن الوحدة تتبع المنتج.
/// </summary>
public sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.HasIndex(x => new { x.PriceVersionId, x.ProductUnitId }).IsUnique();
        builder.HasOne<ProductUnit>().WithMany()
            .HasForeignKey(x => new { x.ProductId, x.ProductUnitId })
            .HasPrincipalKey(x => new { x.ProductId, x.Id });
    }
}
