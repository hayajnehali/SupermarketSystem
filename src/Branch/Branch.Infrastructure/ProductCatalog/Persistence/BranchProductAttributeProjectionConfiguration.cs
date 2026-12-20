using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط تخزين قيم خصائص المنتج المركزية في قاعدة الفرع.
/// </summary>
public sealed class BranchProductAttributeProjectionConfiguration : IEntityTypeConfiguration<BranchProductAttributeProjection>
{
    public void Configure(EntityTypeBuilder<BranchProductAttributeProjection> builder)
    {
        builder.ToTable("ProductAttributes", "catalog", table =>
        {
            table.HasCheckConstraint("CK_ProductAttributes_ValueType_Code", "[ValueType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_ProductAttributes_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
            table.HasCheckConstraint("CK_ProductAttributes_ValueGroup_ExactlyOne",
                "([TextValueAr] IS NOT NULL AND [TextValueEn] IS NOT NULL AND [NumberValue] IS NULL AND [BooleanValue] IS NULL AND [DateValue] IS NULL) OR " +
                "([TextValueAr] IS NULL AND [TextValueEn] IS NULL AND [NumberValue] IS NOT NULL AND [BooleanValue] IS NULL AND [DateValue] IS NULL) OR " +
                "([TextValueAr] IS NULL AND [TextValueEn] IS NULL AND [NumberValue] IS NULL AND [BooleanValue] IS NOT NULL AND [DateValue] IS NULL) OR " +
                "([TextValueAr] IS NULL AND [TextValueEn] IS NULL AND [NumberValue] IS NULL AND [BooleanValue] IS NULL AND [DateValue] IS NOT NULL)");
        });
        builder.HasKey(x => x.ProductAttributeId).HasName("PK_ProductAttributes");
        builder.Property(x => x.ProductAttributeId).ValueGeneratedNever();
        builder.Property(x => x.TextValueAr).HasMaxLength(2000);
        builder.Property(x => x.TextValueEn).HasMaxLength(2000);
        builder.Property(x => x.NumberValue).HasPrecision(18, 6);
        builder.Property(x => x.DateValue).HasColumnType("date");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex(x => new { x.ProductId, x.ProductAttributeDefinitionId }).IsUnique();
        builder.HasOne<BranchProductProjection>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchProductAttributeDefinitionProjection>().WithMany().HasForeignKey(x => x.ProductAttributeDefinitionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
