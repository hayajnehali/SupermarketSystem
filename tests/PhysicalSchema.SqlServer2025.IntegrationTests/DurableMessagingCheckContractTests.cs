using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// إثباتات SQL Server 2025 موجبة وسالبة لقيود sync الدائمة المسمّاة في TD-12 §9.2 و§10.1
/// (F-51-01/F-51-02/F-51-03): 35 قيدًا مسمّى في Central و26 في Branch، مع تحقق فهرس sys.check_constraints
/// من تطابق كتالوج القيود مع السجل التصميمي. عقود DDL معزولة فقط؛ لا يُش منها migration ولا تُعد دليل اعتماد
/// مخطط إنتاجي (قاعدة الخارطة 6).
/// </summary>
public sealed class DurableMessagingCheckContractTests
{
    private const string OversizedEnvelopePayload =
        "N'{\"k\":\"' + REPLICATE(N'x', 131072) + N'\"}'";

    private const string OversizedOutcomePayload =
        "N'{\"k\":\"' + REPLICATE(N'x', 32768) + N'\"}'";

    private static readonly string[] ExpectedCentralCheckNames =
    {
        "CK_OutboxMessages_Payload_IsJson",
        "CK_OutboxMessages_Payload_Size",
        "CK_OutboxMessages_SchemaVersion_Positive",
        "CK_OutboxMessages_AttemptCount_NonNegative",
        "CK_OutboxMessages_DeliveryStatus_Code",
        "CK_OutboxMessages_AggregateSequence_Positive",
        "CK_OutboxMessages_SourceSystem_Code",
        "CK_OutboxMessages_Leased_RequiresLeaseFields",
        "CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt",
        "CK_OutboxMessages_TerminalState_ClearsLease",
        "CK_InboxMessages_Payload_IsJson",
        "CK_InboxMessages_Payload_Size",
        "CK_InboxMessages_OutcomePayload_IsJson",
        "CK_InboxMessages_OutcomePayload_Size",
        "CK_InboxMessages_SchemaVersion_Positive",
        "CK_InboxMessages_AttemptCount_NonNegative",
        "CK_InboxMessages_ProcessingStatus_Code",
        "CK_InboxMessages_SourceSystem_Code",
        "CK_InboxMessages_Processing_RequiresLeaseFields",
        "CK_InboxMessages_AppliedRejected_RequireProcessedOutcome",
        "CK_InboxMessages_Quarantined_RequiresProcessedError",
        "CK_InboxMessages_NonProcessing_ClearsLease",
        "CK_ProcessedOperations_ResultPayload_IsJson",
        "CK_ProcessedOperations_ResultPayload_Size",
        "CK_BranchCommands_Payload_IsJson",
        "CK_BranchCommands_Payload_Size",
        "CK_BranchCommands_OutcomePayload_IsJson",
        "CK_BranchCommands_OutcomePayload_Size",
        "CK_BranchCommands_SchemaVersion_Positive",
        "CK_BranchCommands_CommandStatus_Code",
        "CK_BranchCommands_Leased_RequiresLeaseFields",
        "CK_BranchCommands_Acknowledged_RequiresResult",
        "CK_BranchCommands_TerminalState_ClearsLease",
        "CK_SyncCheckpoints_Direction_Code",
        "CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative",
    };

    private static readonly string[] ExpectedBranchCheckNames =
        ExpectedCentralCheckNames
            .Where(name => !name.StartsWith("CK_BranchCommands_", StringComparison.Ordinal))
            .ToArray();

    /// <summary>
    /// قيود OutboxMessages العشرة: كل صف موجَّب مقبول (حالات التسليم الأربع + سلسلة تجميع موجبة)،
    /// وكل انتهاك لواحد من القيود يُرفض بخطأ 547 — حمولة غير JSON أو أكبر من 262144 بايت،
    /// إصدار مخطط صفري، عدّاد محاولات سالب، حالة تسليم خارج المسموحة، SourceSystem خارج 1/2،
    /// سلسلة تجميع سالبة، صف مستأجر بلا حقول إيجار، صف مُعتمد بلا طابع زمني، وصف نهائي يحتفظ بإيجار.
    /// </summary>
    [Fact]
    public async Task OutboxMessages_Payload_RowLocal_And_Pairing_Checks_Accept_Valid_Rows_And_Reject_Violations()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncOutboxChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        // موجب: أربع حالات التسليم وصف بسلسلة تجميع موجبة.
        await central.ExecuteAsync(OutboxInsert());
        await central.ExecuteAsync(OutboxInsert(
            deliveryStatus: "1",
            leaseOwner: "'worker-1'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
        await central.ExecuteAsync(OutboxInsert(deliveryStatus: "2", acknowledgedAtUtc: "SYSUTCDATETIME()"));
        await central.ExecuteAsync(OutboxInsert(deliveryStatus: "3"));
        await central.ExecuteAsync(OutboxInsert(
            aggregateType: "N'Order'",
            aggregateId: "N'agg-1'",
            aggregateSequence: "5"));

        // سالب: حمولة ليست كائن JSON.
        await AssertConstraintViolationAsync(central, OutboxInsert(payload: "N'[1,2]'"));
        // سالب: حمولة تتجاوز 262144 بايت مع بقاءها JSON صالحًا.
        await AssertConstraintViolationAsync(central, OutboxInsert(payload: OversizedEnvelopePayload));
        // سالب: قيم صف محلية.
        await AssertConstraintViolationAsync(central, OutboxInsert(schemaVersion: "0"));
        await AssertConstraintViolationAsync(central, OutboxInsert(attemptCount: "-1"));
        await AssertConstraintViolationAsync(central, OutboxInsert(deliveryStatus: "4"));
        await AssertConstraintViolationAsync(central, OutboxInsert(sourceSystem: "3"));
        await AssertConstraintViolationAsync(central, OutboxInsert(
            aggregateType: "N'Order'",
            aggregateId: "N'agg-1'",
            aggregateSequence: "-1"));
        // سالب: اقترانات الحالة والعقد الثلاثة.
        await AssertConstraintViolationAsync(central, OutboxInsert(deliveryStatus: "1"));
        await AssertConstraintViolationAsync(central, OutboxInsert(deliveryStatus: "2"));
        await AssertConstraintViolationAsync(central, OutboxInsert(
            deliveryStatus: "3",
            leaseOwner: "'worker-2'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
    }

    /// <summary>
    /// قيود InboxMessages الاثنا عشرة: صفوف موجبة لكل حالات المعالجة الخمس مع حمولة/نتيجة صالحة،
    /// وانتهاكات مرفوضة بخطأ 547 — حمولة خارج كائن JSON أو أكبر من حدودها، إصدار مخطط صفري،
    /// عدّاد محاولات سالب، ProcessingStatus خارج 0..4، SourceSystem خارج 1/2، صف قيد المعالجة بلا إيجار،
    /// صف مُطبَّق/مرفوض بلا زمن معالجة أو رمز نتيجة، صف معزول بلا رمز خطأ، وصف غير قيد المعالجة يحتفظ بإيجار.
    /// </summary>
    [Fact]
    public async Task InboxMessages_Payload_RowLocal_And_Pairing_Checks_Accept_Valid_Rows_And_Reject_Violations()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncInboxChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        // موجب: خمس حالات المعالجة + حمولة ونتيجة JSON صالحتين.
        await central.ExecuteAsync(InboxInsert());
        await central.ExecuteAsync(InboxInsert(payload: "N'{\"a\":1}'"));
        await central.ExecuteAsync(InboxInsert(
            processingStatus: "1",
            leaseOwner: "'worker-1'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
        await central.ExecuteAsync(InboxInsert(
            processingStatus: "2",
            processedAtUtc: "SYSUTCDATETIME()",
            outcomeCode: "'applied'"));
        await central.ExecuteAsync(InboxInsert(
            processingStatus: "3",
            processedAtUtc: "SYSUTCDATETIME()",
            outcomeCode: "'rejected'"));
        await central.ExecuteAsync(InboxInsert(
            processingStatus: "4",
            processedAtUtc: "SYSUTCDATETIME()",
            lastErrorCode: "'E-QUARANTINE'"));
        await central.ExecuteAsync(InboxInsert(
            processingStatus: "2",
            processedAtUtc: "SYSUTCDATETIME()",
            outcomeCode: "'applied'",
            outcomePayload: "N'{\"o\":1}'"));

        // سالب: حمولة ونتيجة.
        await AssertConstraintViolationAsync(central, InboxInsert(payload: "N'[1,2]'"));
        await AssertConstraintViolationAsync(central, InboxInsert(payload: OversizedEnvelopePayload));
        await AssertConstraintViolationAsync(central, InboxInsert(outcomePayload: "N'bad'"));
        await AssertConstraintViolationAsync(central, InboxInsert(outcomePayload: OversizedOutcomePayload));
        // سالب: قيم صف محلية.
        await AssertConstraintViolationAsync(central, InboxInsert(schemaVersion: "0"));
        await AssertConstraintViolationAsync(central, InboxInsert(attemptCount: "-1"));
        await AssertConstraintViolationAsync(central, InboxInsert(processingStatus: "5"));
        await AssertConstraintViolationAsync(central, InboxInsert(sourceSystem: "3"));
        // سالب: اقترانات الحالة والعقد الأربعة.
        await AssertConstraintViolationAsync(central, InboxInsert(processingStatus: "1"));
        await AssertConstraintViolationAsync(central, InboxInsert(processingStatus: "2", outcomeCode: "'applied'"));
        await AssertConstraintViolationAsync(central, InboxInsert(
            processingStatus: "2",
            processedAtUtc: "SYSUTCDATETIME()"));
        await AssertConstraintViolationAsync(central, InboxInsert(
            processingStatus: "4",
            processedAtUtc: "SYSUTCDATETIME()"));
        await AssertConstraintViolationAsync(central, InboxInsert(
            processingStatus: "2",
            processedAtUtc: "SYSUTCDATETIME()",
            outcomeCode: "'applied'",
            leaseOwner: "'worker-3'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
    }

    /// <summary>
    /// قيود ProcessedOperations الحمولة: نتائج JSON صالحة أو NULL مقبولة، ونتيجة ليست كائنًا JSON
    /// أو تتجاوز 65536 بايت تُرفض بخطأ 547.
    /// </summary>
    [Fact]
    public async Task ProcessedOperations_Payload_Checks_Accept_Valid_Rows_And_Reject_NonJson_And_Oversized_Results()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncProcessedChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        await central.ExecuteAsync(ProcessedOperationInsert());
        await central.ExecuteAsync(ProcessedOperationInsert(resultPayload: "N'{\"r\":1}'"));

        await AssertConstraintViolationAsync(central, ProcessedOperationInsert(resultPayload: "N'bad'"));
        await AssertConstraintViolationAsync(central, ProcessedOperationInsert(resultPayload: OversizedOutcomePayload));
    }

    /// <summary>
    /// قيود BranchCommands التسعة المركزية: صور موجبة لكل الحالات المسموحة، وانتهاكات مرفوضة بخطأ 547 —
    /// حمولة أو نتيجة خارج كائن JSON أو أكبر من حدودها، إصدار مخطط صفري، الحالة المحجوزة 3 التي لا تُكتب أبدًا،
    /// صف مستأجر بلا حقول إيجار، صف مُعتمد بلا زمن أو رمز نتيجة، وصف نهائي يحتفظ بإيجار.
    /// </summary>
    [Fact]
    public async Task BranchCommands_Payload_RowLocal_And_Pairing_Checks_Accept_Valid_Rows_And_Reject_Violations()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncBranchCommandChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        // موجب: معلّق، مستأجر، مُعتمد بنتيجة، معزول — بلا إيجار في غير المستأجر.
        await central.ExecuteAsync(BranchCommandsInsert());
        await central.ExecuteAsync(BranchCommandsInsert(
            commandStatus: "1",
            leaseOwner: "'worker-1'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
        await central.ExecuteAsync(BranchCommandsInsert(
            commandStatus: "2",
            acknowledgedAtUtc: "SYSUTCDATETIME()",
            outcomeCode: "'accepted'"));
        await central.ExecuteAsync(BranchCommandsInsert(commandStatus: "4"));
        await central.ExecuteAsync(BranchCommandsInsert(outcomePayload: "N'{\"o\":1}'"));

        // سالب: حمولة ونتيجة.
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(payload: "N'[1,2]'"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(payload: OversizedEnvelopePayload));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(outcomePayload: "N'bad'"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(outcomePayload: OversizedOutcomePayload));
        // سالب: قيم صف محلية، منها الحالة المحجوزة 3.
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(schemaVersion: "0"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(commandStatus: "3"));
        // سالب: اقترانات الحالة والعقد الثلاثة.
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(commandStatus: "1"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(
            commandStatus: "2",
            acknowledgedAtUtc: "SYSUTCDATETIME()"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(commandStatus: "2", outcomeCode: "'ok'"));
        await AssertConstraintViolationAsync(central, BranchCommandsInsert(
            commandStatus: "4",
            leaseOwner: "'worker-2'",
            leaseUntilUtc: "DATEADD(MINUTE, 5, SYSUTCDATETIME())"));
    }

    /// <summary>
    /// قيود SyncCheckpoints: اتجاه 1 و2 مع تسلسل موجب أو NULL مقبولان، واتجاه خارج {1,2}
    /// أو تسلسل سالب يُرفض بخطأ 547.
    /// </summary>
    [Fact]
    public async Task SyncCheckpoints_Direction_And_Sequence_Checks_Accept_Valid_Rows_And_Reject_Violations()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncCheckpointChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        await central.ExecuteAsync(SyncCheckpointInsert(direction: "1", lastAcknowledgedSequence: "100"));
        await central.ExecuteAsync(SyncCheckpointInsert(direction: "2", lastAcknowledgedSequence: "NULL"));

        await AssertConstraintViolationAsync(central, SyncCheckpointInsert(direction: "0"));
        await AssertConstraintViolationAsync(central, SyncCheckpointInsert(direction: "3"));
        await AssertConstraintViolationAsync(central, SyncCheckpointInsert(lastAcknowledgedSequence: "-1"));
    }

    /// <summary>
    /// تطابق كتالوج sys.check_constraints مع السجل التصميمي: Central تحوي القيود المسمّاة الخمسة والثلاثين
    /// بالضبط، وBranch تحوي ستة وعشرين فقط دون جدول BranchCommands المركزية.
    /// </summary>
    [Fact]
    public async Task Named_Check_Catalog_Matches_The_Design_Registry_In_Central_And_Branch_Databases()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncCheckCatalog");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        var centralChecks = await QueryCheckNamesAsync(central);
        Assert.True(
            centralChecks.SetEquals(ExpectedCentralCheckNames),
            DescribeSetDifference("Central", centralChecks, ExpectedCentralCheckNames));

        await using var branch = await SqlServer2025TestDatabase.CreateAsync("BranchSyncCheckCatalog");
        Assert.StartsWith("17.", branch.ProductVersion);
        await branch.ExecuteAsync(DurableMessagingContractSchemas.Branch);

        var branchChecks = await QueryCheckNamesAsync(branch);
        Assert.True(
            branchChecks.SetEquals(ExpectedBranchCheckNames),
            DescribeSetDifference("Branch", branchChecks, ExpectedBranchCheckNames));

        var branchCommandTables = await branch.QueryAsync(
            "SELECT COUNT(*) AS TableCount FROM sys.tables WHERE name = 'BranchCommands';");
        Assert.Equal(0, Convert.ToInt32(branchCommandTables[0]["TableCount"]));
    }

    /// <summary>
    /// المفاتيح الفريدة والمرشّحة تمنع الهويات المكررة: MessageId فريد في Outbox، وثنائي
    /// (SourceSystem, MessageId) في Inbox مع بقاء نفس MessageId من مصدر مختلف مميزًا، ومفتاحا
    /// ProcessedOperations المرشّحان بنطاق الفرع، وCommandId و(BranchId, OperationId, CommandType)
    /// في BranchCommands، و(Direction, BranchId, StreamName) في SyncCheckpoints، وسلسلة التجميع
    /// الثلاثية المرشّحة في Outbox — التكرار يُغلق بخطأ 2601/2627.
    /// </summary>
    [Fact]
    public async Task Messaging_Unique_And_Filtered_Keys_Reject_Duplicate_Identities()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralSyncUniqueKeys");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(DurableMessagingContractSchemas.Central);

        var messageId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(OutboxInsert(messageId: messageId));
        await AssertUniqueViolationAsync(central, OutboxInsert(messageId: messageId));

        await central.ExecuteAsync(OutboxInsert(
            aggregateType: "N'Order'",
            aggregateId: "N'agg-dup'",
            aggregateSequence: "7"));
        await AssertUniqueViolationAsync(central, OutboxInsert(
            aggregateType: "N'Order'",
            aggregateId: "N'agg-dup'",
            aggregateSequence: "7"));

        var inboxMessageId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(InboxInsert(sourceSystem: "1", messageId: inboxMessageId));
        await AssertUniqueViolationAsync(central, InboxInsert(sourceSystem: "1", messageId: inboxMessageId));
        await central.ExecuteAsync(InboxInsert(sourceSystem: "2", messageId: inboxMessageId));

        var scopedOperationId = $"'{Guid.NewGuid()}'";
        var scopedBranchId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(ProcessedOperationInsert(
            processingScope: "N'sync-contract-test'",
            branchId: scopedBranchId,
            operationId: scopedOperationId));
        await AssertUniqueViolationAsync(central, ProcessedOperationInsert(
            processingScope: "N'sync-contract-test'",
            branchId: scopedBranchId,
            operationId: scopedOperationId));
        await central.ExecuteAsync(ProcessedOperationInsert(
            processingScope: "N'sync-contract-test'",
            branchId: "NULL",
            operationId: scopedOperationId));

        var commandId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(BranchCommandsInsert(commandId: commandId));
        await AssertUniqueViolationAsync(central, BranchCommandsInsert(commandId: commandId));

        var commandBranchId = $"'{Guid.NewGuid()}'";
        var commandOperationId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(BranchCommandsInsert(
            branchId: commandBranchId,
            operationId: commandOperationId,
            commandType: "N'Type.A'"));
        await AssertUniqueViolationAsync(central, BranchCommandsInsert(
            branchId: commandBranchId,
            operationId: commandOperationId,
            commandType: "N'Type.A'"));
        await central.ExecuteAsync(BranchCommandsInsert(
            branchId: commandBranchId,
            operationId: commandOperationId,
            commandType: "N'Type.B'"));

        var checkpointBranchId = $"'{Guid.NewGuid()}'";
        await central.ExecuteAsync(SyncCheckpointInsert(direction: "1", branchId: checkpointBranchId));
        await AssertUniqueViolationAsync(central, SyncCheckpointInsert(direction: "1", branchId: checkpointBranchId));
        await central.ExecuteAsync(SyncCheckpointInsert(direction: "2", branchId: checkpointBranchId));
    }

    private static string OutboxInsert(
        string messageId = "NEWID()",
        string schemaVersion = "1",
        string sourceSystem = "1",
        string deliveryStatus = "0",
        string attemptCount = "0",
        string leaseOwner = "NULL",
        string leaseUntilUtc = "NULL",
        string acknowledgedAtUtc = "NULL",
        string payload = "N'{\"a\":1}'",
        string aggregateType = "NULL",
        string aggregateId = "NULL",
        string aggregateSequence = "NULL")
        => $$"""
           INSERT INTO sync.OutboxMessages
               (OutboxMessageId, MessageId, OperationId, MessageType, SchemaVersion, SourceSystem, BranchId,
                AggregateType, AggregateId, AggregateSequence, CorrelationId, CausationId, Payload, PayloadHash,
                OccurredAtUtc, CreatedAtUtc, DeliveryStatus, AttemptCount, AvailableAtUtc, LeaseOwner, LeaseUntilUtc,
                LastAttemptAtUtc, AcknowledgedAtUtc, LastErrorCode, LastErrorAtUtc)
           VALUES
               (NEWID(), {{messageId}}, NEWID(), N'Test.Contract', {{schemaVersion}}, {{sourceSystem}}, NULL,
                {{aggregateType}}, {{aggregateId}}, {{aggregateSequence}}, NEWID(), NULL, {{payload}},
                HASHBYTES('SHA2_256', N'{"a":1}'),
                SYSUTCDATETIME(), SYSUTCDATETIME(), {{deliveryStatus}}, {{attemptCount}}, SYSUTCDATETIME(),
                {{leaseOwner}}, {{leaseUntilUtc}}, NULL, {{acknowledgedAtUtc}}, NULL, NULL);
           """;

    private static string InboxInsert(
        string messageId = "NEWID()",
        string sourceSystem = "1",
        string processingStatus = "0",
        string schemaVersion = "1",
        string attemptCount = "0",
        string leaseOwner = "NULL",
        string leaseUntilUtc = "NULL",
        string processedAtUtc = "NULL",
        string outcomeCode = "NULL",
        string lastErrorCode = "NULL",
        string payload = "NULL",
        string outcomePayload = "NULL")
        => $$"""
           INSERT INTO sync.InboxMessages
               (InboxMessageId, SourceSystem, MessageId, OperationId, MessageType, SchemaVersion, BranchId,
                CorrelationId, CausationId, PayloadHash, Payload, ReceivedAtUtc, ProcessingStatus, LeaseOwner,
                LeaseUntilUtc, AttemptCount, NextAttemptAtUtc, ProcessedAtUtc, OutcomeCode, OutcomePayload,
                LastErrorCode, LastErrorAtUtc)
           VALUES
               (NEWID(), {{sourceSystem}}, {{messageId}}, NEWID(), N'Test.Contract', {{schemaVersion}}, NULL,
                NEWID(), NULL, HASHBYTES('SHA2_256', N'x'), {{payload}}, SYSUTCDATETIME(), {{processingStatus}},
                {{leaseOwner}}, {{leaseUntilUtc}}, {{attemptCount}}, NULL, {{processedAtUtc}}, {{outcomeCode}},
                {{outcomePayload}}, {{lastErrorCode}}, NULL);
           """;

    private static string ProcessedOperationInsert(
        string processingScope = "N'sync-contract-test'",
        string branchId = "NULL",
        string operationId = "NEWID()",
        string resultPayload = "NULL")
        => $$"""
           INSERT INTO sync.ProcessedOperations
               (ProcessedOperationId, ProcessingScope, BranchId, OperationId, OperationType, RequestHash,
                ResultCode, ResultPayload, FirstMessageId, CorrelationId, CompletedAtUtc)
           VALUES
               (NEWID(), {{processingScope}}, {{branchId}}, {{operationId}}, N'Test.Operation',
                HASHBYTES('SHA2_256', N'x'), N'OK', {{resultPayload}}, NULL, NEWID(), SYSUTCDATETIME());
           """;

    private static string BranchCommandsInsert(
        string commandId = "NEWID()",
        string branchId = "NEWID()",
        string operationId = "NEWID()",
        string commandType = "N'Test.Command'",
        string schemaVersion = "1",
        string commandStatus = "0",
        string payload = "N'{\"c\":1}'",
        string leaseOwner = "NULL",
        string leaseUntilUtc = "NULL",
        string acknowledgedAtUtc = "NULL",
        string outcomeCode = "NULL",
        string outcomePayload = "NULL")
        => $$"""
           INSERT INTO sync.BranchCommands
               (BranchCommandId, CommandId, BranchId, ReservationId, OperationId, CommandType, SchemaVersion,
                Payload, PayloadHash, CommandStatus, CreatedAtUtc, AvailableAtUtc, LeaseOwner, LeaseUntilUtc,
                DeliveryCount, LastDeliveredAtUtc, OutcomeCode, OutcomePayload, AcknowledgedAtUtc)
           VALUES
               (NEWID(), {{commandId}}, {{branchId}}, NULL, {{operationId}}, {{commandType}}, {{schemaVersion}},
                {{payload}}, HASHBYTES('SHA2_256', N'x'), {{commandStatus}}, SYSUTCDATETIME(), SYSUTCDATETIME(),
                {{leaseOwner}}, {{leaseUntilUtc}}, 0, NULL, {{outcomeCode}}, {{outcomePayload}},
                {{acknowledgedAtUtc}});
           """;

    private static string SyncCheckpointInsert(
        string direction = "1",
        string branchId = "NEWID()",
        string streamName = "N'test-stream'",
        string lastAcknowledgedSequence = "NULL")
        => $$"""
           INSERT INTO sync.SyncCheckpoints
               (SyncCheckpointId, Direction, BranchId, StreamName, LastAcknowledgedSequence,
                LastAcknowledgedMessageId, UpdatedAtUtc)
           VALUES
               (NEWID(), {{direction}}, {{branchId}}, {{streamName}}, {{lastAcknowledgedSequence}},
                NULL, SYSUTCDATETIME());
           """;

    private static async Task<HashSet<string>> QueryCheckNamesAsync(SqlServer2025TestDatabase database)
    {
        var rows = await database.QueryAsync("""
            SELECT t.name AS TableName, c.name AS CheckName
            FROM sys.check_constraints c
            INNER JOIN sys.tables t ON t.object_id = c.parent_object_id
            WHERE t.name IN ('OutboxMessages', 'InboxMessages', 'ProcessedOperations', 'BranchCommands', 'SyncCheckpoints');
            """);
        return rows.Select(row => (string)row["CheckName"]!).ToHashSet(StringComparer.Ordinal);
    }

    private static string DescribeSetDifference(string scope, HashSet<string> actual, string[] expected)
    {
        var expectedSet = expected.ToHashSet(StringComparer.Ordinal);
        var missing = expectedSet.Except(actual, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        var extra = actual.Except(expectedSet, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        return $"{scope} named CHECK catalog differs from the TD-12 design registry. " +
               $"Missing: [{string.Join(", ", missing)}]. Extra: [{string.Join(", ", extra)}].";
    }

    /// <summary>
    /// انتهاك قيد CHECK أو FOREIGN KEY أو PRIMARY KEY/UNIQUE: SQL Server يرفع الخطأ 547 مع فشل القيد.
    /// </summary>
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    /// <summary>
    /// انتهاك مفتاح فريد: SQL Server يرفع 2601 (فهرس فريد) أو 2627 (قيد UNIQUE).
    /// </summary>
    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Contains(exception.Number, new[] { 2601, 2627 });
    }
}
