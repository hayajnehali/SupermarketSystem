using Central.Domain.Organization.Branches;
using Central.Domain.Organization.RegisteredDevices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Central.Infrastructure.Organization.RegisteredDevices.Persistence;

/// <summary>
/// يضبط أطوال الجهاز وتفرّد رمزه وعلاقته بفرعه.
/// </summary>
public sealed class RegisteredDeviceConfiguration : IEntityTypeConfiguration<RegisteredDevice>
{
    public void Configure(EntityTypeBuilder<RegisteredDevice> builder)
    {
        builder.Property(x => x.DeviceCode).HasMaxLength(50);
        builder.Property(x => x.DisplayName).HasMaxLength(120);
        builder.Property(x => x.ActivationCodeHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.CredentialThumbprint).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.HasIndex(x => x.DeviceCode).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}
