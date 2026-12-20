using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط نسخة تعريف خصائص المنتج المركزية في قاعدة الفرع.
/// </summary>
public sealed class BranchProductAttributeDefinitionProjectionConfiguration : IEntityTypeConfiguration<BranchProductAttributeDefinitionProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductAttributeDefinitionProjection> builder)
    {
        builder.ToTable("ProductAttributeDefinitions", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_ValueType_Code", "[ValueType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_Description_Pair", "([DescriptionAr] IS NULL AND [DescriptionEn] IS NULL) OR ([DescriptionAr] IS NOT NULL AND [DescriptionEn] IS NOT NULL)");
            table.HasCheckConstraint("CK_ProductAttributeDefinitions_UnitLabel_Pair", "([UnitLabelAr] IS NULL AND [UnitLabelEn] IS NULL) OR ([UnitLabelAr] IS NOT NULL AND [UnitLabelEn] IS NOT NULL)");
        });
        builder.HasKey(x => x.ProductAttributeDefinitionId).HasName("PK_ProductAttributeDefinitions");
        builder.Property(x => x.ProductAttributeDefinitionId).ValueGeneratedNever();
        builder.Property(x => x.AttributeCode).HasMaxLength(80).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(120).IsRequired();
        builder.Property(x => x.NameEn).HasMaxLength(120).IsRequired();
        builder.Property(x => x.DescriptionAr).HasMaxLength(500);
        builder.Property(x => x.DescriptionEn).HasMaxLength(500);
        builder.Property(x => x.UnitLabelAr).HasMaxLength(40);
        builder.Property(x => x.UnitLabelEn).HasMaxLength(40);
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => x.AttributeCode).IsUnique();
        builder.HasOne<BranchProductCategoryProjection>().WithMany().HasForeignKey(x => x.ProductCategoryId).OnDelete(DeleteBehavior.NoAction);
    }
}
