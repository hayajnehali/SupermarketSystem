using Branch.Infrastructure.Alerts.Persistence;
using Branch.Infrastructure.Audit.Persistence;
using Branch.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود أحداث التنبيه والتدقيق والأحداث الأمنية المحلية في الفرع.
/// </summary>
public sealed class BranchAuditAndAlertSqlServerTests
{
    private static readonly string[] Tables =
    [
        "alerts.AlertEvents",
        "audit.AuditEntries",
        "audit.AuditChangeDetails",
        "audit.SecurityEvents"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["alerts.AlertEvents"] = "PK_AlertEvents",
        ["audit.AuditEntries"] = "PK_AuditEntries",
        ["audit.AuditChangeDetails"] = "PK_AuditChangeDetails",
        ["audit.SecurityEvents"] = "PK_SecurityEvents"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_AlertEvents_ImportanceSnapshot_Code",
        "CK_AlertEvents_AlertStatus_Code",
        "CK_AuditEntries_ActorType_Code",
        "CK_AuditEntries_Source_Code",
        "CK_AuditEntries_Outcome_Code",
        "CK_SecurityEvents_EventType_Code",
        "CK_SecurityEvents_Severity_Code",
        "CK_SecurityEvents_Source_Code",
        "CK_SecurityEvents_ReviewStatus_Code"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_AlertEvents_EventKey"
    ];

    // EF Core auto-creates the supporting index for the local AuditChangeDetails FK.
    private static readonly string[] ForeignKeyConventionIndexes =
    [
        "IX_AuditChangeDetails_AuditEntryId"
    ];

    private static readonly string[] ForeignKeyPairs =
    [
        "audit.AuditChangeDetails>audit.AuditEntries"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_Indexes_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchAuditAlertContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero));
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

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(),
            indexes.Where(x => (bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());
        Assert.Equal(ForeignKeyConventionIndexes.Order(),
            indexes.Where(x => !(bool)x["IsUnique"]!).Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            "SELECT OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS Dependent, " +
            "OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id) AS Principal, " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Equal(ForeignKeyPairs.Order(), foreignKeys
            .Select(x => $"{(string)x["Dependent"]!}>{(string)x["Principal"]!}").Order());
        Assert.All(foreignKeys, fk => Assert.Equal("NO_ACTION", (string)fk["Action"]!));
    }

    [Fact]
    public async Task Local_Audit_Alert_And_Security_Records_Should_Roundtrip_And_Enforce_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchAuditAlertModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 16, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var branchId = Guid.NewGuid();
        var eventKey = Guid.NewGuid();
        var alert = New<BranchAlertEventProjection>();
        Set(alert, nameof(BranchAlertEventProjection.AlertEventId), Guid.NewGuid());
        Set(alert, nameof(BranchAlertEventProjection.EventKey), eventKey);
        Set(alert, nameof(BranchAlertEventProjection.AlertDefinitionId), Guid.NewGuid());
        Set(alert, nameof(BranchAlertEventProjection.SourceEntityType), "sales.SalesInvoices");
        Set(alert, nameof(BranchAlertEventProjection.SourceEntityId), Guid.NewGuid());
        Set(alert, nameof(BranchAlertEventProjection.BranchId), branchId);
        Set(alert, nameof(BranchAlertEventProjection.ImportanceSnapshot), (byte)3);
        Set(alert, nameof(BranchAlertEventProjection.Title), "Low stock");
        Set(alert, nameof(BranchAlertEventProjection.Description), "Item below reorder threshold.");
        Set(alert, nameof(BranchAlertEventProjection.CreatedAtUtc), now);
        Set(alert, nameof(BranchAlertEventProjection.AlertStatus), (byte)1);
        Set(alert, nameof(BranchAlertEventProjection.CorrelationId), Guid.NewGuid());
        context.Set<BranchAlertEventProjection>().Add(alert);

        var auditEntryId = Guid.NewGuid();
        var auditEntry = New<BranchAuditEntryProjection>();
        Set(auditEntry, nameof(BranchAuditEntryProjection.AuditEntryId), auditEntryId);
        Set(auditEntry, nameof(BranchAuditEntryProjection.ActorType), (byte)1);
        Set(auditEntry, nameof(BranchAuditEntryProjection.ActorId), Guid.NewGuid());
        Set(auditEntry, nameof(BranchAuditEntryProjection.ActionCode), "sales.invoice.confirm");
        Set(auditEntry, nameof(BranchAuditEntryProjection.EntityType), "sales.SalesInvoices");
        Set(auditEntry, nameof(BranchAuditEntryProjection.EntityId), Guid.NewGuid());
        Set(auditEntry, nameof(BranchAuditEntryProjection.BranchId), branchId);
        Set(auditEntry, nameof(BranchAuditEntryProjection.DeviceId), Guid.NewGuid());
        Set(auditEntry, nameof(BranchAuditEntryProjection.OccurredAtUtc), now);
        Set(auditEntry, nameof(BranchAuditEntryProjection.CorrelationId), Guid.NewGuid());
        Set(auditEntry, nameof(BranchAuditEntryProjection.Source), (byte)2);
        Set(auditEntry, nameof(BranchAuditEntryProjection.Outcome), (byte)1);
        context.Set<BranchAuditEntryProjection>().Add(auditEntry);

        var changeDetailId = Guid.NewGuid();
        var changeDetail = New<BranchAuditChangeDetailProjection>();
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.AuditChangeDetailId), changeDetailId);
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.AuditEntryId), auditEntryId);
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.FieldName), "CustomerPhone");
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.OldValue), null);
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.NewValue), null);
        Set(changeDetail, nameof(BranchAuditChangeDetailProjection.IsSensitiveRedacted), true);
        context.Set<BranchAuditChangeDetailProjection>().Add(changeDetail);

        var securityEventId = Guid.NewGuid();
        var security = New<BranchSecurityEventProjection>();
        Set(security, nameof(BranchSecurityEventProjection.SecurityEventId), securityEventId);
        Set(security, nameof(BranchSecurityEventProjection.EventType), (byte)1);
        Set(security, nameof(BranchSecurityEventProjection.ActorUserId), Guid.NewGuid());
        Set(security, nameof(BranchSecurityEventProjection.DeviceId), Guid.NewGuid());
        Set(security, nameof(BranchSecurityEventProjection.BranchId), branchId);
        Set(security, nameof(BranchSecurityEventProjection.OccurredAtUtc), now);
        Set(security, nameof(BranchSecurityEventProjection.DetectionRuleCode), "LOGIN_FAILED_3X");
        Set(security, nameof(BranchSecurityEventProjection.Severity), (byte)2);
        Set(security, nameof(BranchSecurityEventProjection.Details), "Three consecutive failed logins.");
        Set(security, nameof(BranchSecurityEventProjection.Source), (byte)2);
        Set(security, nameof(BranchSecurityEventProjection.ReviewStatus), (byte)1);
        Set(security, nameof(BranchSecurityEventProjection.CorrelationId), Guid.NewGuid());
        context.Set<BranchSecurityEventProjection>().Add(security);

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var storedAlert = await context.Set<BranchAlertEventProjection>()
            .SingleAsync(x => x.EventKey == eventKey);
        Assert.Equal("Low stock", storedAlert.Title);
        Assert.Equal("sales.SalesInvoices", storedAlert.SourceEntityType);
        Assert.Equal((byte)3, storedAlert.ImportanceSnapshot);
        Assert.Equal((byte)1, storedAlert.AlertStatus);
        Assert.Equal(now, storedAlert.CreatedAtUtc);

        var storedEntry = await context.Set<BranchAuditEntryProjection>()
            .SingleAsync(x => x.AuditEntryId == auditEntryId);
        Assert.Equal("sales.invoice.confirm", storedEntry.ActionCode);
        Assert.Equal("sales.SalesInvoices", storedEntry.EntityType);
        Assert.Equal((byte)1, storedEntry.ActorType);
        Assert.Equal((byte)2, storedEntry.Source);
        Assert.Equal((byte)1, storedEntry.Outcome);

        var storedDetail = await context.Set<BranchAuditChangeDetailProjection>()
            .SingleAsync(x => x.AuditChangeDetailId == changeDetailId);
        Assert.Equal("CustomerPhone", storedDetail.FieldName);
        Assert.Null(storedDetail.OldValue);
        Assert.Null(storedDetail.NewValue);
        Assert.True(storedDetail.IsSensitiveRedacted);

        var storedSecurity = await context.Set<BranchSecurityEventProjection>()
            .SingleAsync(x => x.SecurityEventId == securityEventId);
        Assert.Equal("LOGIN_FAILED_3X", storedSecurity.DetectionRuleCode);
        Assert.Equal((byte)1, storedSecurity.EventType);
        Assert.Equal((byte)2, storedSecurity.Severity);
        Assert.Equal((byte)2, storedSecurity.Source);
        Assert.Equal((byte)1, storedSecurity.ReviewStatus);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE alerts.AlertEvents SET ImportanceSnapshot = 9 WHERE AlertEventId = '{storedAlert.AlertEventId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE alerts.AlertEvents SET AlertStatus = 9 WHERE AlertEventId = '{storedAlert.AlertEventId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.AuditEntries SET ActorType = 9 WHERE AuditEntryId = '{auditEntryId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.AuditEntries SET Source = 9 WHERE AuditEntryId = '{auditEntryId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.AuditEntries SET Outcome = 9 WHERE AuditEntryId = '{auditEntryId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.SecurityEvents SET EventType = 9 WHERE SecurityEventId = '{securityEventId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.SecurityEvents SET Severity = 9 WHERE SecurityEventId = '{securityEventId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.SecurityEvents SET Source = 9 WHERE SecurityEventId = '{securityEventId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE audit.SecurityEvents SET ReviewStatus = 9 WHERE SecurityEventId = '{securityEventId}'"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO alerts.AlertEvents (AlertEventId, EventKey, AlertDefinitionId, SourceEntityType, " +
            "SourceEntityId, BranchId, ImportanceSnapshot, Title, Description, CreatedAtUtc, AlertStatus, CorrelationId) " +
            $"VALUES (NEWID(), '{eventKey}', NEWID(), N'dup', NULL, NULL, 1, N'Dup', N'Dup', '{now:O}', 1, NEWID())"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO audit.AuditChangeDetails (AuditChangeDetailId, AuditEntryId, FieldName, OldValue, NewValue, IsSensitiveRedacted) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', N'Field', NULL, NULL, 0)"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM audit.AuditEntries WHERE AuditEntryId = '{auditEntryId}'"));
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
    /// يوفّر لحظة UTC ثابتة لدورة حياة السجلات المحلية المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
