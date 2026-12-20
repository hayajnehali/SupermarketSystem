using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يضبط القيمة المترجمة أو العددية أو المنطقية أو التاريخية لخاصية المنتج.
/// </summary>
public sealed class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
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
        builder.HasKey(x => x.Id).HasName("PK_ProductAttributes");
        builder.Property(x => x.Id).HasColumnName("ProductAttributeId").ValueGeneratedNever();
        builder.Property<Guid>("ProductId").IsRequired();
        builder.Ignore(x => x.ValueType);
        builder.OwnsOne(x => x.Value, value =>
        {
            value.Property(x => x.Type).HasColumnName("ValueType").HasConversion<byte>().IsRequired();
            value.Property(x => x.Number).HasColumnName("NumberValue").HasPrecision(18, 6);
            value.Property(x => x.Boolean).HasColumnName("BooleanValue");
            value.Property(x => x.Date).HasColumnName("DateValue").HasColumnType("date");
            value.OwnsOne(x => x.Text, text =>
            {
                text.Property(x => x.Arabic).HasColumnName("TextValueAr").HasMaxLength(2000);
                text.Property(x => x.English).HasColumnName("TextValueEn").HasMaxLength(2000);
            });
            value.Navigation(x => x.Text).IsRequired(false);
        });
        builder.Navigation(x => x.Value).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
        builder.HasIndex("ProductId", nameof(ProductAttribute.ProductAttributeDefinitionId)).IsUnique();
        builder.HasOne<ProductAttributeDefinition>().WithMany().HasForeignKey(x => x.ProductAttributeDefinitionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
