namespace PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;

/// <summary>
/// عقود DDL المعزولة لجداول sync الدائمة على SQL Server 2025، مشتقّة حرفيًا من TD-12 §3 (تعريفات الجداول)
/// و§9.2 (قيود الحمولة الاثني عشر) و§10.1 (قيود الصف المحلية والعشرة المقترنة). تُغطي Central الجدولين
/// الخامس BranchCommands المركزية والجداول الأربعة المشتركة، وBranch الجداول الأربعة فقط.
/// هذه عقود اختبارية معزولة وليست مخطط إنتاج: لا يُشتق منها migration ولا تُعد دليل اعتماد مخطط فعلي
/// (قاعدة الخارطة 6: اختبار DDL معزول ليس دليلًا على اعتماد المخطط الإنتاجي).
/// </summary>
internal static class DurableMessagingContractSchemas
{
    /// <summary>
    /// جداول sync المشتركة بين Central وBranch: OutboxMessages وInboxMessages وProcessedOperations
    /// وSyncCheckpoints، بجميع قيودها المسمّاة في TD-12 §9.2/§10.1.
    /// </summary>
    private const string SharedTables = """
        EXEC(N'CREATE SCHEMA sync;');

        CREATE TABLE sync.OutboxMessages (
            OutboxMessageId uniqueidentifier NOT NULL CONSTRAINT PK_OutboxMessages PRIMARY KEY,
            MessageId uniqueidentifier NOT NULL,
            OperationId uniqueidentifier NOT NULL,
            MessageType nvarchar(160) NOT NULL,
            SchemaVersion int NOT NULL,
            SourceSystem tinyint NOT NULL,
            BranchId uniqueidentifier NULL,
            AggregateType nvarchar(100) NULL,
            AggregateId nvarchar(160) NULL,
            AggregateSequence bigint NULL,
            CorrelationId uniqueidentifier NOT NULL,
            CausationId uniqueidentifier NULL,
            Payload nvarchar(max) NOT NULL,
            PayloadHash binary(32) NOT NULL,
            OccurredAtUtc datetime2(3) NOT NULL,
            CreatedAtUtc datetime2(3) NOT NULL,
            DeliveryStatus tinyint NOT NULL,
            AttemptCount int NOT NULL CONSTRAINT DF_OutboxMessages_AttemptCount DEFAULT 0,
            AvailableAtUtc datetime2(3) NOT NULL CONSTRAINT DF_OutboxMessages_AvailableAtUtc DEFAULT (SYSUTCDATETIME()),
            LeaseOwner nvarchar(200) NULL,
            LeaseUntilUtc datetime2(3) NULL,
            LastAttemptAtUtc datetime2(3) NULL,
            AcknowledgedAtUtc datetime2(3) NULL,
            LastErrorCode nvarchar(100) NULL,
            LastErrorAtUtc datetime2(3) NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT UX_OutboxMessages_MessageId UNIQUE (MessageId),
            CONSTRAINT CK_OutboxMessages_Payload_IsJson CHECK (ISJSON(Payload, OBJECT) = 1),
            CONSTRAINT CK_OutboxMessages_Payload_Size CHECK (DATALENGTH(Payload) <= 262144),
            CONSTRAINT CK_OutboxMessages_SchemaVersion_Positive CHECK (SchemaVersion > 0),
            CONSTRAINT CK_OutboxMessages_AttemptCount_NonNegative CHECK (AttemptCount >= 0),
            CONSTRAINT CK_OutboxMessages_DeliveryStatus_Code CHECK (DeliveryStatus IN (0,1,2,3)),
            CONSTRAINT CK_OutboxMessages_AggregateSequence_Positive CHECK (AggregateSequence IS NULL OR AggregateSequence > 0),
            CONSTRAINT CK_OutboxMessages_SourceSystem_Code CHECK (SourceSystem IN (1,2)),
            CONSTRAINT CK_OutboxMessages_Leased_RequiresLeaseFields CHECK (DeliveryStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)),
            CONSTRAINT CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt CHECK (DeliveryStatus <> 2 OR AcknowledgedAtUtc IS NOT NULL),
            CONSTRAINT CK_OutboxMessages_TerminalState_ClearsLease CHECK (DeliveryStatus NOT IN (2,3) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL))
        );

        CREATE NONCLUSTERED INDEX IX_OutboxMessages_Dispatch
            ON sync.OutboxMessages (DeliveryStatus, AvailableAtUtc, OutboxMessageId)
            INCLUDE (LeaseUntilUtc, MessageId, MessageType, BranchId)
            WHERE DeliveryStatus < 2;

        CREATE NONCLUSTERED INDEX IX_OutboxMessages_CorrelationId
            ON sync.OutboxMessages (CorrelationId);

        CREATE UNIQUE NONCLUSTERED INDEX UX_OutboxMessages_AggregateSequence
            ON sync.OutboxMessages (AggregateType, AggregateId, AggregateSequence)
            WHERE AggregateType IS NOT NULL AND AggregateId IS NOT NULL AND AggregateSequence IS NOT NULL;

        CREATE TABLE sync.InboxMessages (
            InboxMessageId uniqueidentifier NOT NULL CONSTRAINT PK_InboxMessages PRIMARY KEY,
            SourceSystem tinyint NOT NULL,
            MessageId uniqueidentifier NOT NULL,
            OperationId uniqueidentifier NOT NULL,
            MessageType nvarchar(160) NOT NULL,
            SchemaVersion int NOT NULL,
            BranchId uniqueidentifier NULL,
            CorrelationId uniqueidentifier NOT NULL,
            CausationId uniqueidentifier NULL,
            PayloadHash binary(32) NOT NULL,
            Payload nvarchar(max) NULL,
            ReceivedAtUtc datetime2(3) NOT NULL,
            ProcessingStatus tinyint NOT NULL,
            LeaseOwner nvarchar(200) NULL,
            LeaseUntilUtc datetime2(3) NULL,
            AttemptCount int NOT NULL CONSTRAINT DF_InboxMessages_AttemptCount DEFAULT 0,
            NextAttemptAtUtc datetime2(3) NULL,
            ProcessedAtUtc datetime2(3) NULL,
            OutcomeCode nvarchar(100) NULL,
            OutcomePayload nvarchar(max) NULL,
            LastErrorCode nvarchar(100) NULL,
            LastErrorAtUtc datetime2(3) NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT UX_InboxMessages_SourceSystem_MessageId UNIQUE (SourceSystem, MessageId),
            CONSTRAINT CK_InboxMessages_Payload_IsJson CHECK (ISJSON(Payload, OBJECT) = 1),
            CONSTRAINT CK_InboxMessages_Payload_Size CHECK (DATALENGTH(Payload) <= 262144),
            CONSTRAINT CK_InboxMessages_OutcomePayload_IsJson CHECK (OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1),
            CONSTRAINT CK_InboxMessages_OutcomePayload_Size CHECK (OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536),
            CONSTRAINT CK_InboxMessages_SchemaVersion_Positive CHECK (SchemaVersion > 0),
            CONSTRAINT CK_InboxMessages_AttemptCount_NonNegative CHECK (AttemptCount >= 0),
            CONSTRAINT CK_InboxMessages_ProcessingStatus_Code CHECK (ProcessingStatus IN (0,1,2,3,4)),
            CONSTRAINT CK_InboxMessages_SourceSystem_Code CHECK (SourceSystem IN (1,2)),
            CONSTRAINT CK_InboxMessages_Processing_RequiresLeaseFields CHECK (ProcessingStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)),
            CONSTRAINT CK_InboxMessages_AppliedRejected_RequireProcessedOutcome CHECK (ProcessingStatus NOT IN (2,3) OR (ProcessedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)),
            CONSTRAINT CK_InboxMessages_Quarantined_RequiresProcessedError CHECK (ProcessingStatus <> 4 OR (ProcessedAtUtc IS NOT NULL AND LastErrorCode IS NOT NULL)),
            CONSTRAINT CK_InboxMessages_NonProcessing_ClearsLease CHECK (ProcessingStatus IN (0,1) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL))
        );

        CREATE NONCLUSTERED INDEX IX_InboxMessages_Work
            ON sync.InboxMessages (ProcessingStatus, NextAttemptAtUtc, ReceivedAtUtc, InboxMessageId)
            WHERE ProcessingStatus < 2;

        CREATE NONCLUSTERED INDEX IX_InboxMessages_Operation_SourceSystem
            ON sync.InboxMessages (OperationId, SourceSystem);

        CREATE NONCLUSTERED INDEX IX_InboxMessages_CorrelationId
            ON sync.InboxMessages (CorrelationId);

        CREATE TABLE sync.ProcessedOperations (
            ProcessedOperationId uniqueidentifier NOT NULL CONSTRAINT PK_ProcessedOperations PRIMARY KEY,
            ProcessingScope nvarchar(100) NOT NULL,
            BranchId uniqueidentifier NULL,
            OperationId uniqueidentifier NOT NULL,
            OperationType nvarchar(160) NOT NULL,
            RequestHash binary(32) NOT NULL,
            ResultCode nvarchar(100) NOT NULL,
            ResultPayload nvarchar(max) NULL,
            FirstMessageId uniqueidentifier NULL,
            CorrelationId uniqueidentifier NOT NULL,
            CompletedAtUtc datetime2(3) NOT NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT CK_ProcessedOperations_ResultPayload_IsJson CHECK (ResultPayload IS NULL OR ISJSON(ResultPayload, OBJECT) = 1),
            CONSTRAINT CK_ProcessedOperations_ResultPayload_Size CHECK (ResultPayload IS NULL OR DATALENGTH(ResultPayload) <= 65536)
        );

        CREATE UNIQUE NONCLUSTERED INDEX UX_ProcessedOperations_Scope_Branch_Operation
            ON sync.ProcessedOperations (ProcessingScope, BranchId, OperationId)
            WHERE BranchId IS NOT NULL;

        CREATE UNIQUE NONCLUSTERED INDEX UX_ProcessedOperations_Scope_Operation
            ON sync.ProcessedOperations (ProcessingScope, OperationId)
            WHERE BranchId IS NULL;

        CREATE NONCLUSTERED INDEX IX_ProcessedOperations_CorrelationId
            ON sync.ProcessedOperations (CorrelationId);

        CREATE NONCLUSTERED INDEX IX_ProcessedOperations_CompletedAtUtc
            ON sync.ProcessedOperations (CompletedAtUtc);

        CREATE TABLE sync.SyncCheckpoints (
            SyncCheckpointId uniqueidentifier NOT NULL CONSTRAINT PK_SyncCheckpoints PRIMARY KEY,
            Direction tinyint NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            StreamName nvarchar(160) NOT NULL,
            LastAcknowledgedSequence bigint NULL,
            LastAcknowledgedMessageId uniqueidentifier NULL,
            UpdatedAtUtc datetime2(3) NOT NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT UX_SyncCheckpoints_Direction_BranchId_StreamName UNIQUE (Direction, BranchId, StreamName),
            CONSTRAINT CK_SyncCheckpoints_Direction_Code CHECK (Direction IN (1,2)),
            CONSTRAINT CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative CHECK (LastAcknowledgedSequence IS NULL OR LastAcknowledgedSequence >= 0)
        );
        """;

    /// <summary>
    /// جدول sync.BranchCommands المركزية وحدها (TD-12 §1 بقاعدة الملكية و§3.4) بقيودها المسمّاة التسعة.
    /// </summary>
    private const string CentralBranchCommandsTable = """
        CREATE TABLE sync.BranchCommands (
            BranchCommandId uniqueidentifier NOT NULL CONSTRAINT PK_BranchCommands PRIMARY KEY,
            CommandId uniqueidentifier NOT NULL,
            BranchId uniqueidentifier NOT NULL,
            ReservationId uniqueidentifier NULL,
            OperationId uniqueidentifier NOT NULL,
            CommandType nvarchar(100) NOT NULL,
            SchemaVersion int NOT NULL,
            Payload nvarchar(max) NOT NULL,
            PayloadHash binary(32) NOT NULL,
            CommandStatus tinyint NOT NULL,
            CreatedAtUtc datetime2(3) NOT NULL,
            AvailableAtUtc datetime2(3) NOT NULL CONSTRAINT DF_BranchCommands_AvailableAtUtc DEFAULT (SYSUTCDATETIME()),
            LeaseOwner nvarchar(200) NULL,
            LeaseUntilUtc datetime2(3) NULL,
            DeliveryCount int NOT NULL CONSTRAINT DF_BranchCommands_DeliveryCount DEFAULT 0,
            LastDeliveredAtUtc datetime2(3) NULL,
            OutcomeCode nvarchar(100) NULL,
            OutcomePayload nvarchar(max) NULL,
            AcknowledgedAtUtc datetime2(3) NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT UX_BranchCommands_CommandId UNIQUE (CommandId),
            CONSTRAINT UX_BranchCommands_BranchId_OperationId_CommandType UNIQUE (BranchId, OperationId, CommandType),
            CONSTRAINT CK_BranchCommands_Payload_IsJson CHECK (ISJSON(Payload, OBJECT) = 1),
            CONSTRAINT CK_BranchCommands_Payload_Size CHECK (DATALENGTH(Payload) <= 262144),
            CONSTRAINT CK_BranchCommands_OutcomePayload_IsJson CHECK (OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1),
            CONSTRAINT CK_BranchCommands_OutcomePayload_Size CHECK (OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536),
            CONSTRAINT CK_BranchCommands_SchemaVersion_Positive CHECK (SchemaVersion > 0),
            CONSTRAINT CK_BranchCommands_CommandStatus_Code CHECK (CommandStatus IN (0,1,2,4)),
            CONSTRAINT CK_BranchCommands_Leased_RequiresLeaseFields CHECK (CommandStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)),
            CONSTRAINT CK_BranchCommands_Acknowledged_RequiresResult CHECK (CommandStatus <> 2 OR (AcknowledgedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)),
            CONSTRAINT CK_BranchCommands_TerminalState_ClearsLease CHECK (CommandStatus NOT IN (2,4) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL))
        );

        CREATE NONCLUSTERED INDEX IX_BranchCommands_Poll
            ON sync.BranchCommands (BranchId, CommandStatus, AvailableAtUtc, BranchCommandId)
            INCLUDE (LeaseOwner, LeaseUntilUtc, CommandType, CommandId);

        CREATE NONCLUSTERED INDEX IX_BranchCommands_ReservationId
            ON sync.BranchCommands (ReservationId);
        """;

    /// <summary>
    /// عقد Central الكامل: الجداول الأربعة المشتركة زائد BranchCommands المركزية (35 قيدًا مسمّى).
    /// </summary>
    public const string Central = SharedTables + CentralBranchCommandsTable;

    /// <summary>
    /// عقد Branch: الجداول الأربعة المشتركة فقط دون BranchCommands (26 قيدًا مسمّى).
    /// </summary>
    public const string Branch = SharedTables;
}
