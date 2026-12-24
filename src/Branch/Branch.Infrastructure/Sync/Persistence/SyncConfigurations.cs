using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Sync.Persistence;

/// <summary>
/// يمثّل إعداد صندوق الصادر المحلي بقيود الحالة والإصدار والحمولة والفهارس المفلترة المعتمدة.
/// </summary>
public sealed class BranchOutboxMessageProjectionConfiguration
    : IEntityTypeConfiguration<BranchOutboxMessageProjection>
{
    public void Configure(EntityTypeBuilder<BranchOutboxMessageProjection> builder)
    {
        builder.ToTable("OutboxMessages", "sync", table =>
        {
            table.HasCheckConstraint("CK_OutboxMessages_Payload_IsJson", "ISJSON(Payload, OBJECT) = 1");
            table.HasCheckConstraint("CK_OutboxMessages_Payload_Size", "DATALENGTH(Payload) <= 262144");
            table.HasCheckConstraint("CK_OutboxMessages_SchemaVersion_Positive", "SchemaVersion > 0");
            table.HasCheckConstraint("CK_OutboxMessages_AttemptCount_NonNegative", "AttemptCount >= 0");
            table.HasCheckConstraint("CK_OutboxMessages_DeliveryStatus_Code", "DeliveryStatus IN (0,1,2,3)");
            table.HasCheckConstraint("CK_OutboxMessages_AggregateSequence_Positive",
                "AggregateSequence IS NULL OR AggregateSequence > 0");
            table.HasCheckConstraint("CK_OutboxMessages_SourceSystem_Code", "SourceSystem IN (1,2)");
            table.HasCheckConstraint("CK_OutboxMessages_Leased_RequiresLeaseFields",
                "DeliveryStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)");
            table.HasCheckConstraint("CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt",
                "DeliveryStatus <> 2 OR AcknowledgedAtUtc IS NOT NULL");
            table.HasCheckConstraint("CK_OutboxMessages_TerminalState_ClearsLease",
                "DeliveryStatus NOT IN (2,3) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)");
        });
        builder.HasKey(x => x.OutboxMessageId).HasName("PK_OutboxMessages");
        builder.Property(x => x.OutboxMessageId).ValueGeneratedNever();
        builder.Property(x => x.MessageId).IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.MessageType).HasMaxLength(160).IsRequired();
        builder.Property(x => x.SchemaVersion).IsRequired();
        builder.Property(x => x.SourceSystem).IsRequired();
        builder.Property(x => x.BranchId);
        builder.Property(x => x.AggregateType).HasMaxLength(100);
        builder.Property(x => x.AggregateId).HasMaxLength(160);
        builder.Property(x => x.AggregateSequence);
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property(x => x.CausationId);
        builder.Property(x => x.Payload).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.PayloadHash).HasColumnType("binary(32)").IsRequired();
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.DeliveryStatus).IsRequired();
        builder.Property(x => x.AttemptCount).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.AvailableAtUtc).HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();
        builder.Property(x => x.LeaseOwner).HasMaxLength(200);
        builder.Property(x => x.LeaseUntilUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.LastAttemptAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.AcknowledgedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.LastErrorCode).HasMaxLength(100);
        builder.Property(x => x.LastErrorAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => x.MessageId).IsUnique().HasDatabaseName("UX_OutboxMessages_MessageId");
        builder.HasIndex(x => new { x.DeliveryStatus, x.AvailableAtUtc, x.OutboxMessageId })
            .HasFilter("[DeliveryStatus] IN (0,1)")
            .IncludeProperties(x => new { x.LeaseUntilUtc, x.MessageId, x.MessageType, x.BranchId })
            .HasDatabaseName("IX_OutboxMessages_Dispatch");
        builder.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_OutboxMessages_CorrelationId");
        builder.HasIndex(x => new { x.AggregateType, x.AggregateId, x.AggregateSequence })
            .IsUnique()
            .HasFilter("[AggregateType] IS NOT NULL AND [AggregateId] IS NOT NULL AND [AggregateSequence] IS NOT NULL")
            .HasDatabaseName("UX_OutboxMessages_Aggregate_Sequence");
    }
}

/// <summary>
/// يمثّل إعداد صندوق الوارد المحلي بقيود الحالة والإصدار والمحاولة والحمولة والفهارس المفلترة.
/// </summary>
public sealed class BranchInboxMessageProjectionConfiguration
    : IEntityTypeConfiguration<BranchInboxMessageProjection>
{
    public void Configure(EntityTypeBuilder<BranchInboxMessageProjection> builder)
    {
        builder.ToTable("InboxMessages", "sync", table =>
        {
            table.HasCheckConstraint("CK_InboxMessages_Payload_IsJson", "ISJSON(Payload, OBJECT) = 1");
            table.HasCheckConstraint("CK_InboxMessages_Payload_Size", "DATALENGTH(Payload) <= 262144");
            table.HasCheckConstraint("CK_InboxMessages_OutcomePayload_IsJson",
                "OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1");
            table.HasCheckConstraint("CK_InboxMessages_OutcomePayload_Size",
                "OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536");
            table.HasCheckConstraint("CK_InboxMessages_SchemaVersion_Positive", "SchemaVersion > 0");
            table.HasCheckConstraint("CK_InboxMessages_AttemptCount_NonNegative", "AttemptCount >= 0");
            table.HasCheckConstraint("CK_InboxMessages_ProcessingStatus_Code", "ProcessingStatus IN (0,1,2,3,4)");
            table.HasCheckConstraint("CK_InboxMessages_SourceSystem_Code", "SourceSystem IN (1,2)");
            table.HasCheckConstraint("CK_InboxMessages_Processing_RequiresLeaseFields",
                "ProcessingStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)");
            table.HasCheckConstraint("CK_InboxMessages_AppliedRejected_RequireProcessedOutcome",
                "ProcessingStatus NOT IN (2,3) OR (ProcessedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)");
            table.HasCheckConstraint("CK_InboxMessages_Quarantined_RequiresProcessedError",
                "ProcessingStatus <> 4 OR (ProcessedAtUtc IS NOT NULL AND LastErrorCode IS NOT NULL)");
            table.HasCheckConstraint("CK_InboxMessages_NonProcessing_ClearsLease",
                "ProcessingStatus IN (0,1) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)");
        });
        builder.HasKey(x => x.InboxMessageId).HasName("PK_InboxMessages");
        builder.Property(x => x.InboxMessageId).ValueGeneratedNever();
        builder.Property(x => x.SourceSystem).IsRequired();
        builder.Property(x => x.MessageId).IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.MessageType).HasMaxLength(160).IsRequired();
        builder.Property(x => x.SchemaVersion).IsRequired();
        builder.Property(x => x.BranchId);
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property(x => x.CausationId);
        builder.Property(x => x.PayloadHash).HasColumnType("binary(32)").IsRequired();
        builder.Property(x => x.Payload).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.ReceivedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.ProcessingStatus).IsRequired();
        builder.Property(x => x.LeaseOwner).HasMaxLength(200);
        builder.Property(x => x.LeaseUntilUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.AttemptCount).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.NextAttemptAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.ProcessedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(x => x.OutcomeCode).HasMaxLength(100);
        builder.Property(x => x.OutcomePayload).HasColumnType("nvarchar(max)");
        builder.Property(x => x.LastErrorCode).HasMaxLength(100);
        builder.Property(x => x.LastErrorAtUtc).HasColumnType("datetime2(3)");
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.SourceSystem, x.MessageId }).IsUnique()
            .HasDatabaseName("UX_InboxMessages_SourceSystem_MessageId");
        builder.HasIndex(x => new { x.ProcessingStatus, x.NextAttemptAtUtc, x.ReceivedAtUtc, x.InboxMessageId })
            .HasFilter("[ProcessingStatus] IN (0,1)")
            .HasDatabaseName("IX_InboxMessages_Work");
        builder.HasIndex(x => new { x.OperationId, x.SourceSystem })
            .HasDatabaseName("IX_InboxMessages_OperationId_SourceSystem");
        builder.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_InboxMessages_CorrelationId");
    }
}

/// <summary>
/// يمثّل إعداد سجل العمليات المكتملة بفهارس فريدة مفلترة لنطاق الفرع والنطاق المركزي.
/// </summary>
public sealed class BranchProcessedOperationProjectionConfiguration
    : IEntityTypeConfiguration<BranchProcessedOperationProjection>
{
    public void Configure(EntityTypeBuilder<BranchProcessedOperationProjection> builder)
    {
        builder.ToTable("ProcessedOperations", "sync", table =>
        {
            table.HasCheckConstraint("CK_ProcessedOperations_ResultPayload_IsJson",
                "ResultPayload IS NULL OR ISJSON(ResultPayload, OBJECT) = 1");
            table.HasCheckConstraint("CK_ProcessedOperations_ResultPayload_Size",
                "ResultPayload IS NULL OR DATALENGTH(ResultPayload) <= 65536");
        });
        builder.HasKey(x => x.ProcessedOperationId).HasName("PK_ProcessedOperations");
        builder.Property(x => x.ProcessedOperationId).ValueGeneratedNever();
        builder.Property(x => x.ProcessingScope).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BranchId);
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.OperationType).HasMaxLength(160).IsRequired();
        builder.Property(x => x.RequestHash).HasColumnType("binary(32)").IsRequired();
        builder.Property(x => x.ResultCode).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ResultPayload).HasColumnType("nvarchar(max)");
        builder.Property(x => x.FirstMessageId);
        builder.Property(x => x.CorrelationId).IsRequired();
        builder.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.ProcessingScope, x.BranchId, x.OperationId })
            .IsUnique()
            .HasFilter("[BranchId] IS NOT NULL")
            .HasDatabaseName("UX_ProcessedOperations_ProcessingScope_BranchId_OperationId");
        builder.HasIndex(x => new { x.ProcessingScope, x.OperationId })
            .IsUnique()
            .HasFilter("[BranchId] IS NULL")
            .HasDatabaseName("UX_ProcessedOperations_ProcessingScope_OperationId");
        builder.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_ProcessedOperations_CorrelationId");
    }
}

/// <summary>
/// يمثّل إعداد نقطة تقدم المزامنة بقيد الاتجاه والتسلسل والفهرس الفريد لتدفق الفرع.
/// </summary>
public sealed class BranchSyncCheckpointProjectionConfiguration
    : IEntityTypeConfiguration<BranchSyncCheckpointProjection>
{
    public void Configure(EntityTypeBuilder<BranchSyncCheckpointProjection> builder)
    {
        builder.ToTable("SyncCheckpoints", "sync", table =>
        {
            table.HasCheckConstraint("CK_SyncCheckpoints_Direction_Code", "Direction IN (1,2)");
            table.HasCheckConstraint("CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative",
                "LastAcknowledgedSequence IS NULL OR LastAcknowledgedSequence >= 0");
        });
        builder.HasKey(x => x.SyncCheckpointId).HasName("PK_SyncCheckpoints");
        builder.Property(x => x.SyncCheckpointId).ValueGeneratedNever();
        builder.Property(x => x.Direction).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.StreamName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.LastAcknowledgedSequence);
        builder.Property(x => x.LastAcknowledgedMessageId);
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasIndex(x => new { x.Direction, x.BranchId, x.StreamName }).IsUnique()
            .HasDatabaseName("UX_SyncCheckpoints_Direction_BranchId_StreamName");
    }
}
