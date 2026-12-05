using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لسلامة مراجع حركة المخزون والحجر وطلب الإتلاف في مرتجعات الفرع ونسخة Central.
/// </summary>
public sealed class SalesReturnDispositionInventoryFkTests
{
    [Fact]
    public async Task Branch_Return_Disposition_Must_Reference_Existing_Local_Inventory_Records()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchReturnDispositionFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(BranchSchemaSql);
        await database.ExecuteAsync(BranchSeedSql);

        // The three optional references are valid independently, matching the disposition outcome.
        await database.ExecuteAsync("""
            INSERT INTO sales.SalesReturnDispositions
                (SalesReturnDispositionId, InventoryMovementId, InventoryQuarantineId, InventoryDisposalRequestId)
            VALUES
                ('71000000-0000-0000-0000-000000000001', '72000000-0000-0000-0000-000000000001', NULL, NULL),
                ('71000000-0000-0000-0000-000000000002', NULL, '73000000-0000-0000-0000-000000000001', NULL),
                ('71000000-0000-0000-0000-000000000003', NULL, NULL, '74000000-0000-0000-0000-000000000001'),
                ('71000000-0000-0000-0000-000000000004', NULL, NULL, NULL);
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (SalesReturnDispositionId, InventoryMovementId)
            VALUES
                ('71000000-0000-0000-0000-000000000011', '72000000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (SalesReturnDispositionId, InventoryQuarantineId)
            VALUES
                ('71000000-0000-0000-0000-000000000012', '73000000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (SalesReturnDispositionId, InventoryDisposalRequestId)
            VALUES
                ('71000000-0000-0000-0000-000000000013', '74000000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryMovements
            WHERE InventoryMovementId = '72000000-0000-0000-0000-000000000001';
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryQuarantines
            WHERE InventoryQuarantineId = '73000000-0000-0000-0000-000000000001';
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryDisposalRequests
            WHERE InventoryDisposalRequestId = '74000000-0000-0000-0000-000000000001';
            """);
    }

    [Fact]
    public async Task Central_Return_Disposition_Must_Reference_The_Request_From_The_Same_Source_Branch()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralReturnDispositionFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(CentralSchemaSql);
        await database.ExecuteAsync(CentralSeedSql);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, InventoryDisposalRequestId)
            VALUES
                ('75000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
                 '76000000-0000-0000-0000-000000000001', '74000000-0000-0000-0000-000000000001'),
                ('75000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000002',
                 '76000000-0000-0000-0000-000000000002', NULL);
            """);

        // A valid source request GUID from another Branch must not satisfy this disposition's FK.
        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, InventoryDisposalRequestId)
            VALUES
                ('75000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000002',
                 '76000000-0000-0000-0000-000000000003', '74000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, InventoryDisposalRequestId)
            VALUES
                ('75000000-0000-0000-0000-000000000004', '90000000-0000-0000-0000-000000000001',
                 '76000000-0000-0000-0000-000000000004', '74000000-0000-0000-0000-000000000099');
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryDisposalRequests
            WHERE SourceBranchId = '90000000-0000-0000-0000-000000000001'
              AND SourceRecordId = '74000000-0000-0000-0000-000000000001';
            """);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string BranchSchemaSql = """
        CREATE TABLE inventory.InventoryMovements
        (
            InventoryMovementId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryMovements PRIMARY KEY
        );

        CREATE TABLE inventory.InventoryQuarantines
        (
            InventoryQuarantineId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryQuarantines PRIMARY KEY
        );

        CREATE TABLE inventory.InventoryDisposalRequests
        (
            InventoryDisposalRequestId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryDisposalRequests PRIMARY KEY
        );

        CREATE TABLE sales.SalesReturnDispositions
        (
            SalesReturnDispositionId uniqueidentifier NOT NULL CONSTRAINT PK_SalesReturnDispositions PRIMARY KEY,
            InventoryMovementId uniqueidentifier NULL,
            InventoryQuarantineId uniqueidentifier NULL,
            InventoryDisposalRequestId uniqueidentifier NULL,
            CONSTRAINT FK_SalesReturnDispositions_InventoryMovement
                FOREIGN KEY (InventoryMovementId)
                REFERENCES inventory.InventoryMovements (InventoryMovementId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnDispositions_InventoryQuarantine
                FOREIGN KEY (InventoryQuarantineId)
                REFERENCES inventory.InventoryQuarantines (InventoryQuarantineId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnDispositions_InventoryDisposalRequest
                FOREIGN KEY (InventoryDisposalRequestId)
                REFERENCES inventory.InventoryDisposalRequests (InventoryDisposalRequestId) ON DELETE NO ACTION
        );
        """;

    private const string BranchSeedSql = """
        INSERT INTO inventory.InventoryMovements (InventoryMovementId)
        VALUES ('72000000-0000-0000-0000-000000000001');

        INSERT INTO inventory.InventoryQuarantines (InventoryQuarantineId)
        VALUES ('73000000-0000-0000-0000-000000000001');

        INSERT INTO inventory.InventoryDisposalRequests (InventoryDisposalRequestId)
        VALUES ('74000000-0000-0000-0000-000000000001');
        """;

    private const string CentralSchemaSql = """
        CREATE TABLE inventory.InventoryDisposalRequests
        (
            CentralInventoryDisposalRequestId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryDisposalRequests PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryDisposalRequests_Source UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE sales.SalesReturnDispositions
        (
            CentralSalesReturnDispositionId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesReturnDispositions PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            InventoryDisposalRequestId uniqueidentifier NULL,
            CONSTRAINT AK_SalesReturnDispositions_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_SalesReturnDispositions_InventoryDisposalRequest_Source
                FOREIGN KEY (SourceBranchId, InventoryDisposalRequestId)
                REFERENCES inventory.InventoryDisposalRequests (SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        """;

    private const string CentralSeedSql = """
        INSERT INTO inventory.InventoryDisposalRequests
            (CentralInventoryDisposalRequestId, SourceBranchId, SourceRecordId)
        VALUES
            ('77000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '74000000-0000-0000-0000-000000000001');
        """;
}
