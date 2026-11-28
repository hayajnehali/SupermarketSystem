using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("Countries", "catalog");

        builder.HasKey(x => x.Id).HasName("PK_Countries");
        builder.Property(x => x.Id)
            .HasColumnName("CountryId")
            .ValueGeneratedNever();

        builder.Property(x => x.CountryCode)
            .HasColumnType("char(2)")
            .IsUnicode(false)
            .IsRequired();

        builder.HasIndex(x => x.CountryCode)
            .IsUnique()
            .HasDatabaseName("UX_Countries_CountryCode");

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();

        builder.Property<DateTime>("CreatedAtUtc").HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion();
    }
}
