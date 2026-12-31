using Branch.Domain.Pricing.BranchPriceVersions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Pricing.BranchPriceVersions.Persistence;

/// <summary>
/// يمنع تكرار قائمة الأسعار في الفرع.
/// </summary>
public sealed class BranchPriceVersionConfiguration : IEntityTypeConfiguration<BranchPriceVersion>
{
    public void Configure(EntityTypeBuilder<BranchPriceVersion> builder)
    {
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.PriceVersionId).IsUnique();
    }
}

/// <summary>
/// يضيف فهرس قراءة السعر بالوحدة؛ لا علاقة مع المنتج لأن السعر قد يصل قبل تفعيل منتجه.
/// </summary>
public sealed class BranchProductPriceConfiguration : IEntityTypeConfiguration<BranchProductPrice>
{
    public void Configure(EntityTypeBuilder<BranchProductPrice> builder)
        => builder.HasIndex(x => x.ProductUnitId);
}
