using Central.Domain.Organization.Permissions;
using Central.Domain.Organization.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.Roles.Persistence;

/// <summary>
/// يضبط أطوال الدور وتفرّد رمزه واسمه.
/// </summary>
public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.Property(x => x.RoleCode).HasMaxLength(50);
        builder.Property(x => x.Name).HasMaxLength(120);
        builder.Property(x => x.NormalizedName).HasMaxLength(256);
        builder.Property(x => x.ConcurrencyStamp).HasMaxLength(64);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.RoleCode).IsUnique();
        builder.HasIndex(x => x.NormalizedName).IsUnique();
        // Revoking a permission deletes its link row (TD-55); the database itself never cascades.
        builder.HasMany(x => x.Permissions).WithOne().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

/// <summary>
/// يمنع تكرار الصلاحية نفسها في الدور ويربطها بصلاحية موجودة.
/// </summary>
public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        builder.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId);
    }
}
