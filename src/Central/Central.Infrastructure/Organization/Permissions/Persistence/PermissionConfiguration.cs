using Central.Domain.Organization.Permissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.Permissions.Persistence;

/// <summary>
/// يضبط أطوال الصلاحية وتفرّد رمزها.
/// </summary>
public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.Property(x => x.PermissionCode).HasMaxLength(120);
        builder.Property(x => x.ModuleCode).HasMaxLength(60);
        builder.Property(x => x.ResourceCode).HasMaxLength(80);
        builder.Property(x => x.ActionCode).HasMaxLength(60);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.PermissionCode).IsUnique();
    }
}
