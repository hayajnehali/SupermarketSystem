using Central.Domain.Organization.Branches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Supermarket.Infrastructure.Shared.Persistence;

namespace Central.Infrastructure.Organization.Branches.Persistence;

/// <summary>
/// يضبط أطوال بيانات الفرع وتفرّد رمزه.
/// </summary>
public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.Property(x => x.BranchCode).HasMaxLength(10);
        builder.ComplexProperty(x => x.Name).HasMaxLength(150);
        builder.Property(x => x.Phone).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100);
        builder.HasIndex(x => x.BranchCode).IsUnique();
    }
}
