using Central.Domain.ProductCatalog.Brands;
using Central.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.ProductCatalog.Brands.Persistence;

/// <summary>
/// يضبط أطوال العلامة التجارية وتفرّد رمزها دون حساسية لحالة الأحرف.
/// </summary>
public sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.Property(x => x.BrandCode).HasMaxLength(50).UseCollation(CatalogCollations.CaseInsensitive);
        builder.ComplexProperty(x => x.Name).HasMaxLength(150);
        builder.ComplexProperty(x => x.Description!).HasMaxLength(500);
        builder.HasIndex(x => x.BrandCode).IsUnique();
    }
}
