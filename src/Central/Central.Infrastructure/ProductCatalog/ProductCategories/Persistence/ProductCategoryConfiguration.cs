using Central.Domain.ProductCatalog.ProductCategories;
using Central.Infrastructure.ProductCatalog.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.ProductCatalog.ProductCategories.Persistence;

/// <summary>
/// يضبط أطوال تصنيف المنتجات وتفرّد رمزه دون حساسية لحالة الأحرف وعلاقته بالتصنيف الأب.
/// </summary>
public sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.Property(x => x.CategoryCode).HasMaxLength(50).UseCollation(CatalogCollations.CaseInsensitive);
        builder.ComplexProperty(x => x.Name).HasMaxLength(150);
        builder.ComplexProperty(x => x.Description!).HasMaxLength(500);
        builder.HasIndex(x => x.CategoryCode).IsUnique();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ParentCategoryId);
    }
}
