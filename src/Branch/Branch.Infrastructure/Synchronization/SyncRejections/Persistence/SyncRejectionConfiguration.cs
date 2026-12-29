using Branch.Domain.Synchronization.SyncRejections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Synchronization.SyncRejections.Persistence;

/// <summary>
/// يضبط الأطوال ويضمن صفاً واحداً لكل سجل مرفوض في مساره.
/// </summary>
public sealed class SyncRejectionConfiguration : IEntityTypeConfiguration<SyncRejection>
{
    public void Configure(EntityTypeBuilder<SyncRejection> builder)
    {
        builder.Property(x => x.StreamName).HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(SyncRejection.MaxReasonLength);
        builder.HasIndex(x => new { x.StreamName, x.RecordId }).IsUnique();
    }
}
