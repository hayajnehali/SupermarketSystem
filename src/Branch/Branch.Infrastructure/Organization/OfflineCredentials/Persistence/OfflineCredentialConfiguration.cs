using Branch.Domain.Organization.OfflineCredentials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Organization.OfflineCredentials.Persistence;

/// <summary>
/// يمنع تكرار بيانات الموظف ويضيف فهرس البحث باسم المستخدم.
/// </summary>
public sealed class OfflineCredentialConfiguration : IEntityTypeConfiguration<OfflineCredential>
{
    public void Configure(EntityTypeBuilder<OfflineCredential> builder)
    {
        builder.Property(x => x.UserName).HasMaxLength(256);
        builder.Property(x => x.ProtectedVerifier).HasMaxLength(1024);
        builder.Ignore(x => x.Binding);
        builder.HasIndex(x => x.EmployeeId).IsUnique();
        // Not unique: a user name can move to another employee, and the latest one counts.
        builder.HasIndex(x => x.UserName);
    }
}
