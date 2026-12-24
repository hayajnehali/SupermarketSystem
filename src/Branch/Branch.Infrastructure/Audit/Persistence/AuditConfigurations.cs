using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Audit.Persistence;

/// <summary>
/// يمثّل إعداد قيد التدقيق المحلي بقيود نوع الفاعل والمصدر والنتيجة.
/// </summary>
public sealed class BranchAuditEntryProjectionConfiguration
    : IEntityTypeConfiguration<BranchAuditEntryProjection>
{
    public void Configure(EntityTypeBuilder<BranchAuditEntryProjection> builder)
    {
        builder.ToTable("AuditEntries", "audit", table =>
        {
            table.HasCheckConstraint("CK_AuditEntries_ActorType_Code", "[ActorType] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_AuditEntries_Source_Code", "[Source] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_AuditEntries_Outcome_Code", "[Outcome] IN (1,2,3)");
        });
        builder.HasKey(x => x.AuditEntryId).HasName("PK_AuditEntries");
        builder.Property(x => x.AuditEntryId).ValueGeneratedNever();
        builder.Property(x => x.ActorType).IsRequired();
        builder.Property(x => x.ActorId);
        builder.Property(x => x.ActionCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId);
        builder.Property(x => x.BranchId);
        builder.Property(x => x.DeviceId);
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property(x => x.Source).IsRequired();
        builder.Property(x => x.Outcome).IsRequired();

        builder.HasMany<BranchAuditChangeDetailProjection>().WithOne()
            .HasForeignKey(x => x.AuditEntryId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يمثّل إعداد تفاصيل تغيير الحقول مع القيد المحلي إلى قيد التدقيق.
/// </summary>
public sealed class BranchAuditChangeDetailProjectionConfiguration
    : IEntityTypeConfiguration<BranchAuditChangeDetailProjection>
{
    public void Configure(EntityTypeBuilder<BranchAuditChangeDetailProjection> builder)
    {
        builder.ToTable("AuditChangeDetails", "audit");
        builder.HasKey(x => x.AuditChangeDetailId).HasName("PK_AuditChangeDetails");
        builder.Property(x => x.AuditChangeDetailId).ValueGeneratedNever();
        builder.Property(x => x.AuditEntryId).IsRequired();
        builder.Property(x => x.FieldName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.OldValue);
        builder.Property(x => x.NewValue);
        builder.Property(x => x.IsSensitiveRedacted).IsRequired();
    }
}

/// <summary>
/// يمثّل إعداد الحدث الأمني المحلي بقيود النوع والخطورة والمصدر وحالة المراجعة.
/// </summary>
public sealed class BranchSecurityEventProjectionConfiguration
    : IEntityTypeConfiguration<BranchSecurityEventProjection>
{
    public void Configure(EntityTypeBuilder<BranchSecurityEventProjection> builder)
    {
        builder.ToTable("SecurityEvents", "audit", table =>
        {
            table.HasCheckConstraint("CK_SecurityEvents_EventType_Code", "[EventType] IN (1,2,3,4,5,6)");
            table.HasCheckConstraint("CK_SecurityEvents_Severity_Code", "[Severity] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_SecurityEvents_Source_Code", "[Source] IN (1,2)");
            table.HasCheckConstraint("CK_SecurityEvents_ReviewStatus_Code", "[ReviewStatus] IN (1,2,3,4)");
        });
        builder.HasKey(x => x.SecurityEventId).HasName("PK_SecurityEvents");
        builder.Property(x => x.SecurityEventId).ValueGeneratedNever();
        builder.Property(x => x.EventType).IsRequired();
        builder.Property(x => x.ActorUserId);
        builder.Property(x => x.DeviceId);
        builder.Property(x => x.BranchId);
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.DetectionRuleCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Severity).IsRequired();
        builder.Property(x => x.Details).HasMaxLength(1500);
        builder.Property(x => x.Source).IsRequired();
        builder.Property(x => x.ReviewStatus).IsRequired();
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
    }
}
