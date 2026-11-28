using Central.Domain.ProductCatalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.ProductCatalog.Persistence;

/// <summary>
/// يحدد تخطيط كيان Country في SQL Server، بما في ذلك رمز الدولة الفريد وحقول الاسم العربي والإنجليزي.
/// </summary>
public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("Countries", "catalog");
        builder.HasKey(x => x.Id).HasName("PK_Countries");
        builder.Property(x => x.Id).HasColumnName("CountryId").ValueGeneratedNever();
        builder.Property(x => x.CountryCode).HasColumnType("char(2)").IsUnicode(false).IsRequired();
        builder.HasIndex(x => x.CountryCode).IsUnique().HasDatabaseName("UX_Countries_CountryCode");
        builder.OwnsOne(x => x.Name, owned =>
        {
            owned.Property(x => x.Arabic).HasColumnName("NameAr").HasMaxLength(100).IsRequired();
            owned.Property(x => x.English).HasColumnName("NameEn").HasMaxLength(100).IsRequired();
        });
        builder.Navigation(x => x.Name).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
    }
}