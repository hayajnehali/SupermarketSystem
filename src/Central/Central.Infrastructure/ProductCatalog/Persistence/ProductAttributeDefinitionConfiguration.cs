using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط تعريف خصائص المنتج ونطاق التصنيف والحقول المترجمة.
/// </summary>
public sealed class ProductAttributeDefinitionConfiguration : IEntityTypeConfiguration<ProductAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductAttributeDefinition> builder)
    {
        builder.ToTable("ProductAttributeDefinitions", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_ValueType_Code", "[ValueType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_Description_Pair", "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_UnitLabel_Pair", "([UnitLabelAr] IS NULL AND [UnitLabelEn] IS NULL) OR ([UnitLabelAr] IS NOT NULL AND [UnitLabelEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id).HasName("PK_ProductAttributeDefinitions");
        builder.Property(x => x.Id).HasColumnName("ProductAttributeDefinitionId").ValueGeneratedNever();
        builder.Property(x => x.AttributeCode).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => x.AttributeCode).IsUnique();
        builder.OwnsOne(x => x.Name, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("NameAr").HasMaxLength(120).IsRequired();
            owned.Property(x => x.English).HasColumnName("NameEn").HasMaxLength(120).IsRequired();
        });
        builder.Navigation(x => x.Name).IsRequired();
        builder.OwnsOne(x => x.Description, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("DescriptionAr").HasMaxLength(500);
            owned.Property(x => x.English).HasColumnName("DescriptionEn").HasMaxLength(500);
        });
        builder.OwnsOne(x => x.UnitLabel, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("UnitLabelAr").HasMaxLength(40);
            owned.Property(x => x.English).HasColumnName("UnitLabelEn").HasMaxLength(40);
        });
        builder.Navigation(x => x.Description).IsRequired(false);
        builder.Navigation(x => x.UnitLabel).IsRequired(false);
        builder.Property(x => x.ValueType).HasConversion<byte>().IsRequired();
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ProductCategoryId).OnDelete(DeleteBehavior.NoAction);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
    }
}
