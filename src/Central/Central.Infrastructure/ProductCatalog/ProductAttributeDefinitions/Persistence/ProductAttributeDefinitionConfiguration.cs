using Central.Domain.ProductCatalog.ProductAttributeDefinitions;
using Central.Domain.ProductCatalog.ProductCategories;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.ProductAttributeDefinitions.Persistence;

/// <summary>
/// يضبط أطوال تعريف خاصية المنتج وتفرّد رمزه وعلاقته بالتصنيف.
/// </summary>
public sealed class ProductAttributeDefinitionConfiguration : IEntityTypeConfiguration<ProductAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductAttributeDefinition> builder)
    {
        builder.Property(x => x.AttributeCode).HasMaxLength(80);
        builder.ComplexProperty(x => x.Name).HasMaxLength(120);
        builder.ComplexProperty(x => x.Description!).HasMaxLength(500);
        builder.ComplexProperty(x => x.UnitLabel!).HasMaxLength(40);
        builder.HasIndex(x => x.AttributeCode).IsUnique();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ProductCategoryId);
    }
}
