using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لإسقاط تأكيد MaintenanceWorkLogs في قاعدة Branch.
/// تثبت FK المحلي، اكتمال حقول التأكيد، uniqueness لمفتاح idempotency وRowVersion.
/// هذه DDL معزولة وليست نشرًا لمخطط الإنتاج أو EF Core أو migrations.
/// </summary>
public sealed class BranchMaintenanceWorkLogProjectionContractTests
{
    private static readonly Guid RequestId = Guid.Parse("a6100000-0000-0000-0000-000000000001");
    private static readonly Guid EmployeeId = Guid.Parse("a6200000-0000-0000-0000-000000000001");
    private static readonly Guid OperationId = Guid.Parse("a6300000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Branch_confirmation_projection_enforces_local_parent_and_complete_idempotent_evidence()
    {
        await using var db = await CreateAsync();

        await db.ExecuteAsync($"""
            INSERT maintenance.MaintenanceRequests (MaintenanceRequestId)
            VALUES ('{RequestId}');

            -- A work-log correlation may exist before the Branch records an outcome.
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId)
            VALUES
              ('a6400000-0000-0000-0000-000000000001', '{RequestId}');

            -- A complete positive/negative confirmation carries actor, time and operation identity.
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, BranchOperationalConfirmation,
               ConfirmedByEmployeeId, ConfirmedAtUtc, ConfirmationOperationId, ConfirmationNotes)
            VALUES
              ('a6400000-0000-0000-0000-000000000002', '{RequestId}', 1,
               '{EmployeeId}', '2026-12-13T10:00:00.000', '{OperationId}', N'Confirmed by Branch'),
              ('a6400000-0000-0000-0000-000000000007', '{RequestId}', 0,
               '{EmployeeId}', '2026-12-13T10:01:00.000',
               'a6300000-0000-0000-0000-000000000007', N'Not yet operational');
            """);

        // The Branch work-log cannot point to a request outside this Branch database.
        await AssertSqlViolationAsync(db, """
            INSERT maintenance.MaintenanceWorkLogs (MaintenanceWorkLogId, MaintenanceRequestId)
            VALUES ('a6400000-0000-0000-0000-000000000003',
                    'a6100000-0000-0000-0000-000000000099');
            """);

        // A non-NULL outcome must carry all required confirmation evidence.
        await AssertSqlViolationAsync(db, """
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, BranchOperationalConfirmation,
               ConfirmedAtUtc, ConfirmationOperationId)
            VALUES
              ('a6400000-0000-0000-0000-000000000004',
               'a6100000-0000-0000-0000-000000000001', 1,
               '2026-12-13T10:01:00.000', 'a6300000-0000-0000-0000-000000000002');
            """);

        // A NULL outcome cannot carry a partial actor/time/operation tuple.
        await AssertSqlViolationAsync(db, """
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, ConfirmedByEmployeeId)
            VALUES
              ('a6400000-0000-0000-0000-000000000005',
               'a6100000-0000-0000-0000-000000000001',
               'a6200000-0000-0000-0000-000000000002');
            """);

        // One operation ID cannot be applied to two work-log identities.
        await AssertSqlViolationAsync(db, $"""
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, BranchOperationalConfirmation,
               ConfirmedByEmployeeId, ConfirmedAtUtc, ConfirmationOperationId)
            VALUES
              ('a6400000-0000-0000-0000-000000000006', '{RequestId}', 1,
               '{EmployeeId}', '2026-12-13T10:02:00.000', '{OperationId}');
            """, expectedNumber: 2601);

        // Parent deletion is blocked; the projection is retained as evidence.
        await AssertSqlViolationAsync(db, $"DELETE maintenance.MaintenanceRequests WHERE MaintenanceRequestId='{RequestId}';");

        await AssertFkCatalogAsync(db);
        await AssertCheckCatalogAsync(db);
        await AssertIdempotencyIndexCatalogAsync(db);
        await AssertRowVersionCatalogAsync(db);
        var localForeignKeys = await db.QueryAsync("""
            SELECT fk.name
            FROM sys.foreign_keys fk
            JOIN sys.tables t ON t.object_id=fk.parent_object_id
            JOIN sys.schemas s ON s.schema_id=t.schema_id
            WHERE s.name='maintenance' AND t.name='MaintenanceWorkLogs';
            """);
        Assert.Single(localForeignKeys);
    }

    private static async Task<SqlServer2025TestDatabase> CreateAsync()
    {
        var db = await SqlServer2025TestDatabase.CreateAsync("BranchMaintenanceWorkLogProjection");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA maintenance;");
        await db.ExecuteAsync(Schema);
        return db;
    }

    private static async Task AssertSqlViolationAsync(
        SqlServer2025TestDatabase db,
        string sql,
        int expectedNumber = 547)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => db.ExecuteAsync(sql));
        Assert.Equal(expectedNumber, exception.Number);
    }

    private static async Task AssertFkCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT fk.delete_referential_action AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys fk
            WHERE fk.name='FK_Branch_MaintenanceWorkLogs_Request';
            """);
        var row = Assert.Single(rows);
        Assert.Equal((byte)0, Convert.ToByte(row["DeleteAction"]));
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
    }

    private static async Task AssertCheckCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT is_disabled AS IsDisabled, is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints
            WHERE name='CK_MaintenanceWorkLogs_BranchConfirmation_Complete';
            """);
        var row = Assert.Single(rows);
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
    }

    private static async Task AssertIdempotencyIndexCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT i.is_unique AS IsUnique, i.has_filter AS HasFilter,
                   i.is_disabled AS IsDisabled, i.filter_definition AS FilterDefinition
            FROM sys.indexes i
            JOIN sys.tables t ON t.object_id=i.object_id
            JOIN sys.schemas s ON s.schema_id=t.schema_id
            WHERE s.name='maintenance' AND t.name='MaintenanceWorkLogs'
              AND i.name='UX_Branch_MaintenanceWorkLogs_ConfirmationOperationId';
            """);
        var row = Assert.Single(rows);
        Assert.True(Convert.ToBoolean(row["IsUnique"]));
        Assert.True(Convert.ToBoolean(row["HasFilter"]));
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.Contains("IS NOT NULL", Convert.ToString(row["FilterDefinition"]), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertRowVersionCatalogAsync(SqlServer2025TestDatabase db)
    {
        var rows = await db.QueryAsync("""
            SELECT c.system_type_id AS SystemTypeId, c.max_length AS MaxLength
            FROM sys.columns c
            JOIN sys.tables t ON t.object_id=c.object_id
            JOIN sys.schemas s ON s.schema_id=t.schema_id
            WHERE s.name='maintenance' AND t.name='MaintenanceWorkLogs'
              AND c.name='RowVersion';
            """);
        var row = Assert.Single(rows);
        Assert.Equal((byte)189, Convert.ToByte(row["SystemTypeId"]));
        Assert.Equal((short)8, Convert.ToInt16(row["MaxLength"]));
    }

    private const string Schema = """
        CREATE TABLE maintenance.MaintenanceRequests
        (
            MaintenanceRequestId uniqueidentifier NOT NULL
                CONSTRAINT PK_Branch_MaintenanceRequests PRIMARY KEY
        );

        CREATE TABLE maintenance.MaintenanceWorkLogs
        (
            MaintenanceWorkLogId uniqueidentifier NOT NULL
                CONSTRAINT PK_Branch_MaintenanceWorkLogs PRIMARY KEY,
            MaintenanceRequestId uniqueidentifier NOT NULL,
            BranchOperationalConfirmation bit NULL,
            ConfirmedByEmployeeId uniqueidentifier NULL,
            ConfirmedAtUtc datetime2(3) NULL,
            ConfirmationOperationId uniqueidentifier NULL,
            ConfirmationNotes nvarchar(1000) NULL,
            RowVersion rowversion NOT NULL,
            CONSTRAINT FK_Branch_MaintenanceWorkLogs_Request
                FOREIGN KEY (MaintenanceRequestId)
                REFERENCES maintenance.MaintenanceRequests(MaintenanceRequestId)
                ON DELETE NO ACTION,
            CONSTRAINT CK_MaintenanceWorkLogs_BranchConfirmation_Complete CHECK
            (
                (BranchOperationalConfirmation IS NULL
                 AND ConfirmedByEmployeeId IS NULL
                 AND ConfirmedAtUtc IS NULL
                 AND ConfirmationOperationId IS NULL)
                OR
                (BranchOperationalConfirmation IS NOT NULL
                 AND ConfirmedByEmployeeId IS NOT NULL
                 AND ConfirmedAtUtc IS NOT NULL
                 AND ConfirmationOperationId IS NOT NULL)
            )
        );

        CREATE UNIQUE INDEX UX_Branch_MaintenanceWorkLogs_ConfirmationOperationId
            ON maintenance.MaintenanceWorkLogs(ConfirmationOperationId)
            WHERE ConfirmationOperationId IS NOT NULL;
        """;
}
