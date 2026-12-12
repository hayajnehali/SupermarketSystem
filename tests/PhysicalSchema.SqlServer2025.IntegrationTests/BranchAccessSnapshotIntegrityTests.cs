using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-41-01 وF-41-02 لعلاقات جلسات الفرع وقيود تفعيل لقطة الصلاحيات.
/// تثبت عقود SQL المحلية فقط؛ معاملة نشر اللقطة والتحقق من وجود لقطة بعد التفعيل تبقيان مسؤولية التطبيق.
/// </summary>
public sealed class BranchAccessSnapshotIntegrityTests
{
    [Fact]
    public async Task Employee_Session_Must_Reference_Employee_And_Device_In_The_Same_Snapshot()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchAccessSnapshotFk");
        Assert.StartsWith("17.", database.ProductVersion);

        await database.ExecuteAsync("CREATE SCHEMA org;");
        await database.ExecuteAsync(SchemaSql);

        await database.ExecuteAsync("""
            INSERT INTO org.BranchAccessSnapshots (BranchAccessSnapshotId, IsActive)
            VALUES
                ('b4100000-0000-0000-0000-000000000001', 1),
                ('b4100000-0000-0000-0000-000000000002', 0);

            INSERT INTO org.BranchAccessSnapshotEmployees
                (BranchAccessSnapshotId, EmployeeId)
            VALUES ('b4100000-0000-0000-0000-000000000001',
                    'b4110000-0000-0000-0000-000000000001');

            INSERT INTO org.BranchAccessSnapshotDevices
                (BranchAccessSnapshotId, DeviceId)
            VALUES
                ('b4100000-0000-0000-0000-000000000001',
                 'b4120000-0000-0000-0000-000000000001'),
                ('b4100000-0000-0000-0000-000000000002',
                 'b4120000-0000-0000-0000-000000000002');

            INSERT INTO org.BranchEmployeeSessions
                (BranchEmployeeSessionId, BranchAccessSnapshotId, EmployeeId, DeviceId)
            VALUES
                ('b4130000-0000-0000-0000-000000000001',
                 'b4100000-0000-0000-0000-000000000001',
                 'b4110000-0000-0000-0000-000000000001',
                 'b4120000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO org.BranchEmployeeSessions
                (BranchEmployeeSessionId, BranchAccessSnapshotId, EmployeeId, DeviceId)
            VALUES
                ('b4130000-0000-0000-0000-000000000002',
                 'b4100000-0000-0000-0000-000000000001',
                 'b4110000-0000-0000-0000-000000000099',
                 'b4120000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO org.BranchEmployeeSessions
                (BranchEmployeeSessionId, BranchAccessSnapshotId, EmployeeId, DeviceId)
            VALUES
                ('b4130000-0000-0000-0000-000000000003',
                 'b4100000-0000-0000-0000-000000000001',
                 'b4110000-0000-0000-0000-000000000001',
                 'b4120000-0000-0000-0000-000000000002');
            """);

        var foreignKeys = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName,
                   fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted,
                   COUNT(fkc.constraint_column_id) AS ColumnCount
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc
                ON fkc.constraint_object_id = fk.object_id
            WHERE fk.parent_object_id = OBJECT_ID(N'org.BranchEmployeeSessions')
              AND fk.referenced_object_id IN
                  (OBJECT_ID(N'org.BranchAccessSnapshotEmployees'),
                   OBJECT_ID(N'org.BranchAccessSnapshotDevices'))
            GROUP BY fk.name, fk.delete_referential_action_desc, fk.is_disabled, fk.is_not_trusted;
            """);

        Assert.Equal(2, foreignKeys.Count);
        Assert.All(foreignKeys, row =>
        {
            Assert.Equal("NO_ACTION", row["DeleteAction"]?.ToString());
            Assert.Equal(false, row["IsDisabled"]);
            Assert.Equal(false, row["IsNotTrusted"]);
            Assert.Equal(2, Convert.ToInt32(row["ColumnCount"]));
        });

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM org.BranchAccessSnapshotEmployees
            WHERE BranchAccessSnapshotId = 'b4100000-0000-0000-0000-000000000001'
              AND EmployeeId = 'b4110000-0000-0000-0000-000000000001';
            """);
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM org.BranchAccessSnapshotDevices
            WHERE BranchAccessSnapshotId = 'b4100000-0000-0000-0000-000000000001'
              AND DeviceId = 'b4120000-0000-0000-0000-000000000001';
            """);
    }

    [Fact]
    public async Task Filtered_Unique_Index_Allows_Bootstrap_But_Rejects_A_Second_Active_Snapshot()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchAccessSnapshotActive");
        Assert.StartsWith("17.", database.ProductVersion);

        await database.ExecuteAsync("CREATE SCHEMA org;");
        await database.ExecuteAsync("""
            CREATE TABLE org.BranchAccessSnapshots
            (
                BranchAccessSnapshotId uniqueidentifier NOT NULL
                    CONSTRAINT PK_BranchAccessSnapshots PRIMARY KEY,
                IsActive bit NOT NULL
            );

            CREATE UNIQUE INDEX UX_BranchAccessSnapshots_Active
                ON org.BranchAccessSnapshots (IsActive)
                WHERE IsActive = 1;
            """);

        // Initial provisioning is the only permitted zero-active state.
        var initiallyActive = await database.QueryAsync("""
            SELECT COUNT(*) AS ActiveCount
            FROM org.BranchAccessSnapshots
            WHERE IsActive = 1;
            """);
        Assert.Equal(0, Convert.ToInt32(initiallyActive[0]["ActiveCount"]));

        await database.ExecuteAsync("""
            INSERT INTO org.BranchAccessSnapshots (BranchAccessSnapshotId, IsActive)
            VALUES ('b4100000-0000-0000-0000-000000000011', 1);
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO org.BranchAccessSnapshots (BranchAccessSnapshotId, IsActive)
            VALUES ('b4100000-0000-0000-0000-000000000012', 1);
            """);

        await database.ExecuteAsync("""
            INSERT INTO org.BranchAccessSnapshots (BranchAccessSnapshotId, IsActive)
            VALUES ('b4100000-0000-0000-0000-000000000013', 0);
            """);

        var indexes = await database.QueryAsync("""
            SELECT i.is_unique, i.has_filter, i.filter_definition
            FROM sys.indexes AS i
            WHERE i.object_id = OBJECT_ID(N'org.BranchAccessSnapshots')
              AND i.name = N'UX_BranchAccessSnapshots_Active';
            """);
        var index = Assert.Single(indexes);
        Assert.Equal(true, index["is_unique"]);
        Assert.Equal(true, index["has_filter"]);
        Assert.Contains("IsActive", index["filter_definition"]?.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Contains(exception.Number, new[] { 2601, 2627 });
    }

    private const string SchemaSql = """
        CREATE TABLE org.BranchAccessSnapshots
        (
            BranchAccessSnapshotId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchAccessSnapshots PRIMARY KEY,
            IsActive bit NOT NULL
        );

        CREATE TABLE org.BranchAccessSnapshotEmployees
        (
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            EmployeeId uniqueidentifier NOT NULL,
            CONSTRAINT PK_BranchAccessSnapshotEmployees
                PRIMARY KEY (BranchAccessSnapshotId, EmployeeId),
            CONSTRAINT FK_BranchAccessSnapshotEmployees_Snapshots
                FOREIGN KEY (BranchAccessSnapshotId)
                REFERENCES org.BranchAccessSnapshots (BranchAccessSnapshotId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.BranchAccessSnapshotDevices
        (
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            DeviceId uniqueidentifier NOT NULL,
            CONSTRAINT PK_BranchAccessSnapshotDevices
                PRIMARY KEY (BranchAccessSnapshotId, DeviceId),
            CONSTRAINT FK_BranchAccessSnapshotDevices_Snapshots
                FOREIGN KEY (BranchAccessSnapshotId)
                REFERENCES org.BranchAccessSnapshots (BranchAccessSnapshotId)
                ON DELETE NO ACTION
        );

        CREATE TABLE org.BranchEmployeeSessions
        (
            BranchEmployeeSessionId uniqueidentifier NOT NULL
                CONSTRAINT PK_BranchEmployeeSessions PRIMARY KEY,
            BranchAccessSnapshotId uniqueidentifier NOT NULL,
            EmployeeId uniqueidentifier NOT NULL,
            DeviceId uniqueidentifier NOT NULL,
            CONSTRAINT FK_BranchEmployeeSessions_SnapshotEmployees
                FOREIGN KEY (BranchAccessSnapshotId, EmployeeId)
                REFERENCES org.BranchAccessSnapshotEmployees
                    (BranchAccessSnapshotId, EmployeeId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_BranchEmployeeSessions_SnapshotDevices
                FOREIGN KEY (BranchAccessSnapshotId, DeviceId)
                REFERENCES org.BranchAccessSnapshotDevices
                    (BranchAccessSnapshotId, DeviceId)
                ON DELETE NO ACTION
        );
        """;
}
