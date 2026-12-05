using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لمراجع حركات المخزون والحجر وطلبات الإتلاف في سجل مرتجعات Central.
/// </summary>
public sealed class CentralSalesReturnDispositionInventoryFkTests
{
    [Fact]
    public async Task Central_Return_Disposition_Must_Resolve_Inventory_Parents_Within_The_Same_Source_Branch()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralReturnDispositionFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(SchemaSql);
        await database.ExecuteAsync(SeedSql);

        // Each optional source reference resolves to the Central projection from the same Branch.
        await database.ExecuteAsync("""
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, SalesReturnLineId,
                 InventoryMovementId, InventoryQuarantineId, InventoryDisposalRequestId)
            VALUES
                ('71000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000001', NULL, NULL),
                ('71000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000001',
                 NULL, '40000000-0000-0000-0000-000000000001', NULL),
                ('71000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000001',
                 NULL, NULL, '60000000-0000-0000-0000-000000000001'),
                ('71000000-0000-0000-0000-000000000004', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000004', '50000000-0000-0000-0000-000000000001',
                 NULL, NULL, NULL);
            """);

        // A valid source GUID from another Branch must not satisfy any of the three optional FKs.
        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, SalesReturnLineId, InventoryMovementId)
            VALUES
                ('71000000-0000-0000-0000-000000000011', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000011', '50000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002');
            """);
        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, SalesReturnLineId, InventoryQuarantineId)
            VALUES
                ('71000000-0000-0000-0000-000000000012', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000012', '50000000-0000-0000-0000-000000000001',
                 '40000000-0000-0000-0000-000000000002');
            """);
        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, SalesReturnLineId, InventoryDisposalRequestId)
            VALUES
                ('71000000-0000-0000-0000-000000000013', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000013', '50000000-0000-0000-0000-000000000001',
                 '60000000-0000-0000-0000-000000000002');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnDispositions
                (CentralSalesReturnDispositionId, SourceBranchId, SourceRecordId, SalesReturnLineId, InventoryMovementId)
            VALUES
                ('71000000-0000-0000-0000-000000000014', '90000000-0000-0000-0000-000000000001',
                 '70000000-0000-0000-0000-000000000014', '50000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000099');
            """);

        // NO ACTION protects all referenced projection parents from physical deletion.
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryMovements
            WHERE SourceBranchId = '90000000-0000-0000-0000-000000000001'
              AND SourceRecordId = '30000000-0000-0000-0000-000000000001';
            """);
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryQuarantines
            WHERE SourceBranchId = '90000000-0000-0000-0000-000000000001'
              AND SourceRecordId = '40000000-0000-0000-0000-000000000001';
            """);
        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM inventory.InventoryDisposalRequests
            WHERE SourceBranchId = '90000000-0000-0000-0000-000000000001'
              AND SourceRecordId = '60000000-0000-0000-0000-000000000001';
            """);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string SchemaSql = """
        CREATE TABLE inventory.InventoryMovements
        (
            CentralInventoryMovementId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryMovements PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryMovements_SourceRecord UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE inventory.InventoryQuarantines
        (
            CentralInventoryQuarantineId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryQuarantines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryQuarantines_SourceRecord UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE inventory.InventoryDisposalRequests
        (
            CentralInventoryDisposalRequestId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryDisposalRequests PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryDisposalRequests_SourceRecord UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE sales.SalesReturnLines
        (
            CentralSalesReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesReturnLines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesReturnLines_SourceRecord UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE sales.SalesReturnDispositions
        (
            CentralSalesReturnDispositionId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesReturnDispositions PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesReturnLineId uniqueidentifier NOT NULL,
            InventoryMovementId uniqueidentifier NULL,
            InventoryQuarantineId uniqueidentifier NULL,
            InventoryDisposalRequestId uniqueidentifier NULL,
            CONSTRAINT AK_SalesReturnDispositions_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_SalesReturnDispositions_ReturnLine
                FOREIGN KEY (SourceBranchId, SalesReturnLineId)
                REFERENCES sales.SalesReturnLines (SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnDispositions_InventoryMovement
                FOREIGN KEY (SourceBranchId, InventoryMovementId)
                REFERENCES inventory.InventoryMovements (SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnDispositions_InventoryQuarantine
                FOREIGN KEY (SourceBranchId, InventoryQuarantineId)
                REFERENCES inventory.InventoryQuarantines (SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnDispositions_InventoryDisposalRequest
                FOREIGN KEY (SourceBranchId, InventoryDisposalRequestId)
                REFERENCES inventory.InventoryDisposalRequests (SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        """;

    private const string SeedSql = """
        INSERT INTO inventory.InventoryMovements
            (CentralInventoryMovementId, SourceBranchId, SourceRecordId)
        VALUES
            ('31000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '30000000-0000-0000-0000-000000000001'),
            ('31000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000002',
             '30000000-0000-0000-0000-000000000002');

        INSERT INTO inventory.InventoryQuarantines
            (CentralInventoryQuarantineId, SourceBranchId, SourceRecordId)
        VALUES
            ('41000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '40000000-0000-0000-0000-000000000001'),
            ('41000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000002',
             '40000000-0000-0000-0000-000000000002');

        INSERT INTO inventory.InventoryDisposalRequests
            (CentralInventoryDisposalRequestId, SourceBranchId, SourceRecordId)
        VALUES
            ('61000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '60000000-0000-0000-0000-000000000001'),
            ('61000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000002',
             '60000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesReturnLines
            (CentralSalesReturnLineId, SourceBranchId, SourceRecordId)
        VALUES
            ('51000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '50000000-0000-0000-0000-000000000001');
        """;
        