using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.Sync.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود صندوقي الصادر والوارد وسجل العمليات ونقاط المزامنة المحلية.
/// </summary>
public sealed class BranchSyncSqlServerTests
{
    private static readonly string[] Tables =
    [
        "sync.OutboxMessages",
        "sync.InboxMessages",
        "sync.ProcessedOperations",
        "sync.SyncCheckpoints"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sync.OutboxMessages"] = "PK_OutboxMessages",
        ["sync.InboxMessages"] = "PK_InboxMessages",
        ["sync.ProcessedOperations"] = "PK_ProcessedOperations",
        ["sync.SyncCheckpoints"] = "PK_SyncCheckpoints"
    };

    private static readonly string[] ApprovedChecks =
    [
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
        "CK_SyncCheckpoints_Direction_Code",
        "CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_OutboxMessages_MessageId",
        "UX_OutboxMessages_Aggregate_Sequence",
        "UX_InboxMessages_SourceSystem_MessageId",
        "UX_ProcessedOperations_ProcessingScope_BranchId_OperationId",
        "UX_ProcessedOperations_ProcessingScope_OperationId",
        "UX_SyncCheckpoints_Direction_BranchId_StreamName"
    ];

    private static readonly string[] NonUniqueIndexes =
    [
        "IX_OutboxMessages_Dispatch",
        "IX_OutboxMessages_CorrelationId",
        "IX_InboxMessages_Work",
        "IX_InboxMessages_OperationId_SourceSystem",
        "IX_InboxMessages_CorrelationId",
        "IX_ProcessedOperations_CorrelationId"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_And_Indexes_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchSyncContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 17, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        foreach (var table in Tables)
            Assert.Equal(PrimaryKeys[table], await ReadPrimaryKeyNameAsync(database, table));

        var approved = ReadApprovedTableColumns();
        foreach (var table in Tables)
        {
            var columns = await ReadColumnsAsync(database, table);
            var expected = approved[table];
            Assert.Equal(expected.Count, columns.Count);
            foreach (var column in columns)
            {
                var name = (string)column["Name"]!;
                Assert.True(expected.TryGetValue(name, out var definition), $"Unexpected column {table}.{name}");
                Assert.Equal(definition.Type, FormatSqlType(column));
                Assert.Equal(definition.Nullable, (bool)column["IsNullable"]!);
            }
        }

        var tableList = string.Join(", ", Tables.Select(t => $"OBJECT_ID('{t}')"));
        var checks = await database.QueryAsync(
            $"SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN ({tableList})");
        Assert.Equal(ApprovedChecks.Order(), checks.Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            $"SELECT name AS Name FROM sys.foreign_keys WHERE parent_object_id IN ({tableList})");
        Assert.Empty(foreignKeys);

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique, i.filter_definition AS Filter " +
            "FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(),
            indexes.Where(x => (bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());
        Assert.Equal(NonUniqueIndexes.Order(),
            indexes.Where(x => !(bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());

        var byName = indexes.ToDictionary(x => (string)x["Name"]!, x => x["Filter"] as string);
        Assert.Equal("([DeliveryStatus] IN ((0), (1)))", byName["IX_OutboxMessages_Dispatch"]);
        Assert.Equal("([AggregateType] IS NOT NULL AND [AggregateId] IS NOT NULL AND [AggregateSequence] IS NOT NULL)",
            byName["UX_OutboxMessages_Aggregate_Sequence"]);
        Assert.Equal("([ProcessingStatus] IN ((0), (1)))", byName["IX_InboxMessages_Work"]);
        Assert.Equal("([BranchId] IS NOT NULL)",
            byName["UX_ProcessedOperations_ProcessingScope_BranchId_OperationId"]);
        Assert.Equal("([BranchId] IS NULL)",
            byName["UX_ProcessedOperations_ProcessingScope_OperationId"]);

        var dispatchIncludes = await database.QueryAsync(
            "SELECT c.name AS Name FROM sys.indexes AS i " +
            "JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1 " +
            "JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id " +
            "WHERE i.object_id = OBJECT_ID('sync.OutboxMessages') AND i.name = 'IX_OutboxMessages_Dispatch'");
        Assert.Equal(new[] { "BranchId", "LeaseUntilUtc", "MessageId", "MessageType" }.Order(),
            dispatchIncludes.Select(x => (string)x["Name"]!).Order());
    }

    [Fact]
    public async Task Sync_Tables_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchSyncModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 18, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var branchId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        var hash = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var payload = """{"schemaVersion":1,"data":"ok"}""";

        var outbox = New<BranchOutboxMessageProjection>();
        Set(outbox, nameof(BranchOutboxMessageProjection.OutboxMessageId), Guid.NewGuid());
        Set(outbox, nameof(BranchOutboxMessageProjection.MessageId), messageId);
        Set(outbox, nameof(BranchOutboxMessageProjection.OperationId), operationId);
        Set(outbox, nameof(BranchOutboxMessageProjection.MessageType), "branch.sale.completed.v1");
        Set(outbox, nameof(BranchOutboxMessageProjection.SchemaVersion), 1);
        Set(outbox, nameof(BranchOutboxMessageProjection.SourceSystem), (byte)2);
        Set(outbox, nameof(BranchOutboxMessageProjection.BranchId), branchId);
        Set(outbox, nameof(BranchOutboxMessageProjection.AggregateType), "SalesInvoice");
        Set(outbox, nameof(BranchOutboxMessageProjection.AggregateId), "inv-1");
        Set(outbox, nameof(BranchOutboxMessageProjection.AggregateSequence), 1L);
        Set(outbox, nameof(BranchOutboxMessageProjection.CorrelationId), Guid.NewGuid());
        Set(outbox, nameof(BranchOutboxMessageProjection.CausationId), null);
        Set(outbox, nameof(BranchOutboxMessageProjection.Payload), payload);
        Set(outbox, nameof(BranchOutboxMessageProjection.PayloadHash), hash);
        Set(outbox, nameof(BranchOutboxMessageProjection.OccurredAtUtc), now);
        Set(outbox, nameof(BranchOutboxMessageProjection.CreatedAtUtc), now);
        Set(outbox, nameof(BranchOutboxMessageProjection.DeliveryStatus), (byte)2);
        Set(outbox, nameof(BranchOutboxMessageProjection.AttemptCount), 1);
        Set(outbox, nameof(BranchOutboxMessageProjection.AvailableAtUtc), now);
        Set(outbox, nameof(BranchOutboxMessageProjection.LeaseOwner), null);
        Set(outbox, nameof(BranchOutboxMessageProjection.LeaseUntilUtc), null);
        Set(outbox, nameof(BranchOutboxMessageProjection.LastAttemptAtUtc), now);
        Set(outbox, nameof(BranchOutboxMessageProjection.AcknowledgedAtUtc), now);
        Set(outbox, nameof(BranchOutboxMessageProjection.LastErrorCode), null);
        Set(outbox, nameof(BranchOutboxMessageProjection.LastErrorAtUtc), null);
        context.Set<BranchOutboxMessageProjection>().Add(outbox);

        var inboxId = Guid.NewGuid();
        var inbox = New<BranchInboxMessageProjection>();
        Set(inbox, nameof(BranchInboxMessageProjection.InboxMessageId), inboxId);
        Set(inbox, nameof(BranchInboxMessageProjection.SourceSystem), (byte)1);
        Set(inbox, nameof(BranchInboxMessageProjection.MessageId), Guid.NewGuid());
        Set(inbox, nameof(BranchInboxMessageProjection.OperationId), Guid.NewGuid());
        Set(inbox, nameof(BranchInboxMessageProjection.MessageType), "catalog.product.updated.v1");
        Set(inbox, nameof(BranchInboxMessageProjection.SchemaVersion), 1);
        Set(inbox, nameof(BranchInboxMessageProjection.BranchId), branchId);
        Set(inbox, nameof(BranchInboxMessageProjection.CorrelationId), Guid.NewGuid());
        Set(inbox, nameof(BranchInboxMessageProjection.CausationId), null);
        Set(inbox, nameof(BranchInboxMessageProjection.PayloadHash), hash);
        Set(inbox, nameof(BranchInboxMessageProjection.Payload), payload);
        Set(inbox, nameof(BranchInboxMessageProjection.ReceivedAtUtc), now);
        Set(inbox, nameof(BranchInboxMessageProjection.ProcessingStatus), (byte)2);
        Set(inbox, nameof(BranchInboxMessageProjection.LeaseOwner), null);
        Set(inbox, nameof(BranchInboxMessageProjection.LeaseUntilUtc), null);
        Set(inbox, nameof(BranchInboxMessageProjection.AttemptCount), 1);
        Set(inbox, nameof(BranchInboxMessageProjection.NextAttemptAtUtc), null);
        Set(inbox, nameof(BranchInboxMessageProjection.ProcessedAtUtc), now);
        Set(inbox, nameof(BranchInboxMessageProjection.OutcomeCode), "APPLIED");
        Set(inbox, nameof(BranchInboxMessageProjection.OutcomePayload), """{"ok":true}""");
        Set(inbox, nameof(BranchInboxMessageProjection.LastErrorCode), null);
        Set(inbox, nameof(BranchInboxMessageProjection.LastErrorAtUtc), null);
        context.Set<BranchInboxMessageProjection>().Add(inbox);

        var processedId = Guid.NewGuid();
        var processed = New<BranchProcessedOperationProjection>();
        Set(processed, nameof(BranchProcessedOperationProjection.ProcessedOperationId), processedId);
        Set(processed, nameof(BranchProcessedOperationProjection.ProcessingScope), "branch.pos.sales");
        Set(processed, nameof(BranchProcessedOperationProjection.BranchId), branchId);
        Set(processed, nameof(BranchProcessedOperationProjection.OperationId), operationId);
        Set(processed, nameof(BranchProcessedOperationProjection.OperationType), "sale.complete");
        Set(processed, nameof(BranchProcessedOperationProjection.RequestHash), hash);
        Set(processed, nameof(BranchProcessedOperationProjection.ResultCode), "COMPLETED");
        Set(processed, nameof(BranchProcessedOperationProjection.ResultPayload), """{"result":"ok"}""");
        Set(processed, nameof(BranchProcessedOperationProjection.FirstMessageId), messageId);
        Set(processed, nameof(BranchProcessedOperationProjection.CorrelationId), Guid.NewGuid());
        Set(processed, nameof(BranchProcessedOperationProjection.CompletedAtUtc), now);
        context.Set<BranchProcessedOperationProjection>().Add(processed);

        var checkpointId = Guid.NewGuid();
        var checkpoint = New<BranchSyncCheckpointProjection>();
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.SyncCheckpointId), checkpointId);
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.Direction), (byte)1);
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.BranchId), branchId);
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.StreamName), "catalog");
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.LastAcknowledgedSequence), 42L);
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.LastAcknowledgedMessageId), messageId);
        Set(checkpoint, nameof(BranchSyncCheckpointProjection.UpdatedAtUtc), now);
        context.Set<BranchSyncCheckpointProjection>().Add(checkpoint);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedOutbox = await context.Set<BranchOutboxMessageProjection>().SingleAsync(x => x.MessageId == messageId);
        Assert.Equal("branch.sale.completed.v1", storedOutbox.MessageType);
        Assert.Equal(hash, storedOutbox.PayloadHash);
        Assert.Equal(payload, storedOutbox.Payload);
        Assert.Equal((byte)2, storedOutbox.DeliveryStatus);
        Assert.Equal((byte)2, storedOutbox.SourceSystem);
        Assert.Equal(1L, storedOutbox.AggregateSequence);

        var storedInbox = await context.Set<BranchInboxMessageProjection>().SingleAsync(x => x.InboxMessageId == inboxId);
        Assert.Equal("catalog.product.updated.v1", storedInbox.MessageType);
        Assert.Equal((byte)2, storedInbox.ProcessingStatus);
        Assert.Equal("APPLIED", storedInbox.OutcomeCode);
        Assert.Equal("""{"ok":true}""", storedInbox.OutcomePayload);

        var storedProcessed = await context.Set<BranchProcessedOperationProjection>()
            .SingleAsync(x => x.ProcessedOperationId == processedId);
        Assert.Equal("branch.pos.sales", storedProcessed.ProcessingScope);
        Assert.Equal(branchId, storedProcessed.BranchId);
        Assert.Equal("COMPLETED", storedProcessed.ResultCode);
        Assert.Equal(hash, storedProcessed.RequestHash);

        var storedCheckpoint = await context.Set<BranchSyncCheckpointProjection>()
            .SingleAsync(x => x.SyncCheckpointId == checkpointId);
        Assert.Equal((byte)1, storedCheckpoint.Direction);
        Assert.Equal("catalog", storedCheckpoint.StreamName);
        Assert.Equal(42L, storedCheckpoint.LastAcknowledgedSequence);
        Assert.Equal(messageId, storedCheckpoint.LastAcknowledgedMessageId);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET Payload = N'not-json' WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET Payload = N'{{\"a\":\"' + REPLICATE(CAST(N'x' AS nvarchar(max)), 131073) + N'\"}}' WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET SchemaVersion = 0 WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET AttemptCount = -1 WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET DeliveryStatus = 9 WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET AggregateSequence = 0 WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET SourceSystem = 9 WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET DeliveryStatus = 1, LeaseOwner = NULL, LeaseUntilUtc = NULL WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET DeliveryStatus = 2, AcknowledgedAtUtc = NULL WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.OutboxMessages SET DeliveryStatus = 2, AcknowledgedAtUtc = '{now:O}', LeaseOwner = N'worker', LeaseUntilUtc = '{now:O}' WHERE MessageId = '{messageId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.OutboxMessages (OutboxMessageId, MessageId, OperationId, MessageType, SchemaVersion, SourceSystem, " +
            "BranchId, AggregateType, AggregateId, AggregateSequence, CorrelationId, CausationId, Payload, PayloadHash, " +
            "OccurredAtUtc, CreatedAtUtc, DeliveryStatus, AttemptCount, AvailableAtUtc) " +
            $"VALUES (NEWID(), '{messageId}', NEWID(), N'dup', 1, 2, NULL, NULL, NULL, NULL, NEWID(), NULL, N'{{}}', 0x0102, '{now:O}', '{now:O}', 0, 0, '{now:O}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.OutboxMessages (OutboxMessageId, MessageId, OperationId, MessageType, SchemaVersion, SourceSystem, " +
            "BranchId, AggregateType, AggregateId, AggregateSequence, CorrelationId, CausationId, Payload, PayloadHash, " +
            "OccurredAtUtc, CreatedAtUtc, DeliveryStatus, AttemptCount, AvailableAtUtc) " +
            $"VALUES (NEWID(), NEWID(), NEWID(), N'dup', 1, 2, NULL, N'SalesInvoice', N'inv-1', 1, NEWID(), NULL, N'{{}}', 0x0102, '{now:O}', '{now:O}', 0, 0, '{now:O}')"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET Payload = N'[]' WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET OutcomePayload = N'not-json' WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET OutcomePayload = N'{{\"a\":\"' + REPLICATE(CAST(N'x' AS nvarchar(max)), 40000) + N'\"}}' WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET SchemaVersion = 0 WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET AttemptCount = -1 WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET ProcessingStatus = 9 WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET SourceSystem = 9 WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET ProcessingStatus = 1, LeaseOwner = NULL, LeaseUntilUtc = NULL WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET ProcessingStatus = 2, ProcessedAtUtc = NULL WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET ProcessingStatus = 4, ProcessedAtUtc = NULL, LastErrorCode = N'E' WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.InboxMessages SET ProcessingStatus = 2, ProcessedAtUtc = '{now:O}', OutcomeCode = N'OK', LeaseOwner = N'w', LeaseUntilUtc = '{now:O}' WHERE InboxMessageId = '{inboxId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.InboxMessages (InboxMessageId, SourceSystem, MessageId, OperationId, MessageType, SchemaVersion, " +
            "BranchId, CorrelationId, CausationId, PayloadHash, Payload, ReceivedAtUtc, ProcessingStatus, LeaseOwner, LeaseUntilUtc, " +
            "AttemptCount, NextAttemptAtUtc, ProcessedAtUtc, OutcomeCode, OutcomePayload, LastErrorCode, LastErrorAtUtc) " +
            $"VALUES (NEWID(), 1, '{storedInbox.MessageId}', NEWID(), N'dup', 1, NULL, NEWID(), NULL, 0x01, N'{{}}', '{now:O}', 0, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, NULL)"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.ProcessedOperations SET ResultPayload = N'not-json' WHERE ProcessedOperationId = '{processedId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.ProcessedOperations SET ResultPayload = N'{{\"a\":\"' + REPLICATE(CAST(N'x' AS nvarchar(max)), 40000) + N'\"}}' WHERE ProcessedOperationId = '{processedId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.ProcessedOperations (ProcessedOperationId, ProcessingScope, BranchId, OperationId, OperationType, " +
            "RequestHash, ResultCode, ResultPayload, FirstMessageId, CorrelationId, CompletedAtUtc) " +
            $"VALUES (NEWID(), N'branch.pos.sales', '{branchId}', '{operationId}', N'dup', 0x01, N'OK', NULL, NULL, NEWID(), '{now:O}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.ProcessedOperations (ProcessedOperationId, ProcessingScope, BranchId, OperationId, OperationType, " +
            "RequestHash, ResultCode, ResultPayload, FirstMessageId, CorrelationId, CompletedAtUtc) " +
            $"VALUES (NEWID(), N'central.scope', NULL, '{Guid.NewGuid()}', N'op', 0x01, N'OK', NULL, NULL, NEWID(), '{now:O}');" +
            "INSERT INTO sync.ProcessedOperations (ProcessedOperationId, ProcessingScope, BranchId, OperationId, OperationType, " +
            "RequestHash, ResultCode, ResultPayload, FirstMessageId, CorrelationId, CompletedAtUtc) " +
            $"SELECT NEWID(), N'central.scope', NULL, OperationId, N'op2', 0x01, N'OK', NULL, NULL, NEWID(), '{now:O}' " +
            "FROM sync.ProcessedOperations WHERE ProcessingScope = N'central.scope'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.SyncCheckpoints SET Direction = 3 WHERE SyncCheckpointId = '{checkpointId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE sync.SyncCheckpoints SET LastAcknowledgedSequence = -1 WHERE SyncCheckpointId = '{checkpointId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO sync.SyncCheckpoints (SyncCheckpointId, Direction, BranchId, StreamName, LastAcknowledgedSequence, " +
            $"LastAcknowledgedMessageId, UpdatedAtUtc) VALUES (NEWID(), 1, '{branchId}', N'catalog', NULL, NULL, '{now:O}')"));
    }

    private static Dictionary<string, Dictionary<string, (string Type, bool Nullable)>> ReadApprovedTableColumns()
    {
        var result = new Dictionary<string, Dictionary<string, (string Type, bool Nullable)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in Tables)
            result[table] = new Dictionary<string, (string Type, bool Nullable)>(StringComparer.OrdinalIgnoreCase);
        var repositoryRoot = FindRepositoryRoot();
        using var csv = new TextFieldParser(Path.Combine(repositoryRoot, "docs", "technical-design",
            "approval-packages", "branch-column-source-register.csv"));
        csv.SetDelimiters(",");
        csv.HasFieldsEnclosedInQuotes = true;
        csv.ReadFields();
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields()!;
            if (!result.TryGetValue(row[0], out var columns)) continue;
            var storeType = row[3].Split(" COLLATE ", StringSplitOptions.TrimEntries)[0];
            columns[row[2]] = (storeType, row[4].Equals("Yes", StringComparison.OrdinalIgnoreCase));
        }
        return result;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static T New<T>() where T : class => (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;

    private static void Set(object entity, string propertyName, object? value) =>
        entity.GetType().GetProperty(propertyName)!.SetValue(entity, value);

    private static async Task<string> ReadPrimaryKeyNameAsync(SqlServer2025TestDatabase database, string table)
    {
        var rows = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            $"WHERE kc.parent_object_id = OBJECT_ID('{table}') AND kc.type = 'PK'");
        return (string)Assert.Single(rows)["Name"]!;
    }

    private static Task<IReadOnlyList<Dictionary<string, object?>>> ReadColumnsAsync(
        SqlServer2025TestDatabase database,
        string table) =>
        database.QueryAsync(
            "SELECT c.name AS Name, t.name AS TypeName, c.max_length AS MaxLength, c.precision AS [Precision], " +
            "c.scale AS Scale, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            $"WHERE c.object_id = OBJECT_ID('{table}')");

    private static string FormatSqlType(Dictionary<string, object?> column)
    {
        var typeName = (string)column["TypeName"]!;
        var maxLength = Convert.ToInt32(column["MaxLength"]);
        var precision = Convert.ToInt32(column["Precision"]);
        var scale = Convert.ToInt32(column["Scale"]);
        return typeName switch
        {
            "timestamp" => "rowversion",
            "nvarchar" => maxLength == -1 ? "nvarchar(max)" : $"nvarchar({maxLength / 2})",
            "binary" => $"binary({maxLength})",
            "char" => $"char({maxLength})",
            "decimal" => $"decimal({precision},{scale})",
            "datetime2" => $"datetime2({scale})",
            _ => typeName
        };
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    private static async Task AssertSqlErrorAsync(int expectedNumber, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            var sqlException = FindSqlException(exception);
            Assert.True(
                sqlException is not null,
                $"Expected SQL Server error {expectedNumber}, got {exception.GetType().Name}: {exception.Message}");
            Assert.Equal(expectedNumber, sqlException!.Number);
            return;
        }

        throw new InvalidOperationException($"Expected SQL Server error {expectedNumber}, but no exception was thrown.");
    }

    private static SqlException? FindSqlException(Exception exception) =>
        exception switch
        {
            SqlException sqlException => sqlException,
            { InnerException: { } innerException } => FindSqlException(innerException),
            _ => null
        };

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لدورة حياة رسائل المزامنة المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
