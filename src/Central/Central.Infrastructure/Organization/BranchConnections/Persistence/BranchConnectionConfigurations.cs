using Central.Domain.Organization.BranchConnections;
using Central.Domain.Organization.Branches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.BranchConnections.Persistence;

/// <summary>
/// يضمن اتصالاً واحداً لكل فرع ويضبط طول البصمة.
/// </summary>
public sealed class BranchConnectionConfiguration : IEntityTypeConfiguration<BranchConnection>
{
    public void Configure(EntityTypeBuilder<BranchConnection> builder)
    {
        builder.Property(x => x.AccessHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.BranchId).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}

/// <summary>
/// يضبط بصمة المفتاح وتفرّدها، وهي ما يُبحث به عن الفرع المتصل.
/// </summary>
public sealed class BranchConnectionKeyConfiguration : IEntityTypeConfiguration<BranchConnectionKey>
{
    public void Configure(EntityTypeBuilder<BranchConnectionKey> builder)
    {
        builder.Property(x => x.KeyHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.KeyHash).IsUnique();
    }
}
