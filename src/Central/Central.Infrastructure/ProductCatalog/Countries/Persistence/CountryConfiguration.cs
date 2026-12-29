using Central.Domain.ProductCatalog.Countries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.ProductCatalog.Countries.Persistence;

/// <summary>
/// يضبط رمز الدولة ISO بطول ثابت وتفرّده وطول اسمها.
/// </summary>
public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.Property(x => x.CountryCode).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        builder.ComplexProperty(x => x.Name).HasMaxLength(100);
        builder.HasIndex(x => x.CountryCode).IsUnique();
    }
}
