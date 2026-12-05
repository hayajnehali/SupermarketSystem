using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لإثبات مفاتيح Central المحلية المقيّدة بـ SourceBranchId في إسقاطات POS.
/// </summary>
public sealed class CentralPosProjectionBatchFkTests
{
    [Fact]
    public async Task Central_Pos_Projections_Must_Enforce_Branch_Product_Unit_And_Original_Line_Tuples()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPosProjectionF46");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(CentralSchemaSql);
        await database.ExecuteAsync(CentralSeedSql);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesInvoiceBatchIssues
                (CentralSalesInvoiceBatchIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
                 InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('81000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001',
                 '20000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesInvoiceBatchIssues
                (CentralSalesInvoiceBatchIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
                 InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('81000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001',
                 '20000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesInvoiceBatchIssues
                (CentralSalesInvoiceBatchIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
                 InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('81000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000003',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
                 '20000000-0000-0000-0000-000000000002');
            """);

        await database.ExecuteAsync("""
            INSERT INTO sales.CompositeSaleComponentIssues
                (CentralCompositeSaleComponentIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
                 InventoryBatchId, ComponentProductId, ComponentProductUnitId)
            VALUES
                ('82000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
                 '83000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
                 '20000000-0000-0000-0000-000000000002');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.CompositeSaleComponentIssues
                (CentralCompositeSaleComponentIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
                 InventoryBatchId, ComponentProductId, ComponentProductUnitId)
            VALUES
                ('82000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
                 '83000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000002',
                 '20000000-0000-0000-0000-000000000002');
            """);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesReturnBatchAllocations
                (CentralSalesReturnBatchAllocationId, SourceBranchId, SourceRecordId, SalesReturnLineId,
                 SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('84000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
                 '85000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnBatchAllocations
                (CentralSalesReturnBatchAllocationId, SourceBranchId, SourceRecordId, SalesReturnLineId,
                 SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('84000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
                 '85000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnBatchAllocations
                (CentralSalesReturnBatchAllocationId, SourceBranchId, SourceRecordId, SalesReturnLineId,
                 SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('84000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000001',
                 '85000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000003',
                 '80000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001');
            """);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string CentralSchemaSql = """
        CREATE SCHEMA inventory;
        CREATE SCHEMA sales;

        CREATE TABLE inventory.InventoryBatches
        (
            CentralInventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_CentralInventoryBatches PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryBatches_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT AK_InventoryBatches_SourceRecord_Product_Unit UNIQUE (SourceBranchId, SourceRecordId, ProductId, ProductUnitId)
        );

        CREATE TABLE sales.SalesInvoiceLines
        (
            CentralSalesInvoiceLineId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesInvoiceLines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesInvoiceLines_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT AK_SalesInvoiceLines_SourceRecord_Product_Unit UNIQUE (SourceBranchId, SourceRecordId, ProductId, ProductUnitId)
        );

        CREATE TABLE sales.SalesInvoiceBatchIssues
        (
            CentralSalesInvoiceBatchIssueId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesInvoiceBatchIssues PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesInvoiceBatchIssues_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT AK_SalesInvoiceBatchIssues_SourceRecord_Line UNIQUE (SourceBranchId, SourceRecordId, SalesInvoiceLineId),
            CONSTRAINT FK_SalesInvoiceBatchIssues_InvoiceLine_Product_Unit
                FOREIGN KEY (SourceBranchId, SalesInvoiceLineId, ProductId, ProductUnitId)
                REFERENCES sales.SalesInvoiceLines (SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesInvoiceBatchIssues_InventoryBatch_Product_Unit
                FOREIGN KEY (SourceBranchId, InventoryBatchId, ProductId, ProductUnitId)
                REFERENCES inventory.InventoryBatches (SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.CompositeSaleComponentIssues
        (
            CentralCompositeSaleComponentIssueId uniqueidentifier NOT NULL CONSTRAINT PK_CentralCompositeSaleComponentIssues PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            ComponentProductId uniqueidentifier NOT NULL,
            ComponentProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_CompositeSaleComponentIssues_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_CompositeSaleComponentIssues_InvoiceLine
                FOREIGN KEY (SourceBranchId, SalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceLines (SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_CompositeSaleComponentIssues_InventoryBatch_Product_Unit
                FOREIGN KEY (SourceBranchId, InventoryBatchId, ComponentProductId, ComponentProductUnitId)
                REFERENCES inventory.InventoryBatches (SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalesReturnLines
        (
            CentralSalesReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesReturnLines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceLineId uniqueidentifier NULL,
            CONSTRAINT AK_SalesReturnLines_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT AK_SalesReturnLines_SourceRecord_OriginalLine UNIQUE (SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId)
        );

        CREATE TABLE sales.SalesReturnBatchAllocations
        (
            CentralSalesReturnBatchAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_CentralSalesReturnBatchAllocations PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesReturnLineId uniqueidentifier NOT NULL,
            SalesInvoiceBatchIssueId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceLineId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesReturnBatchAllocations_SourceRecord UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_SalesReturnBatchAllocations_ReturnLine_OriginalLine
                FOREIGN KEY (SourceBranchId, SalesReturnLineId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesReturnLines (SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnBatchAllocations_BatchIssue_OriginalLine
                FOREIGN KEY (SourceBranchId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceBatchIssues (SourceBranchId, SourceRecordId, SalesInvoiceLineId) ON DELETE NO ACTION
        );
        """;

    private const string CentralSeedSql = """
        INSERT INTO inventory.InventoryBatches
            (CentralInventoryBatchId, SourceBranchId, SourceRecordId, ProductId, ProductUnitId)
        VALUES
            ('31000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001',
             '20000000-0000-0000-0000-000000000001'),
            ('31000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
             '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
             '20000000-0000-0000-0000-000000000002'),
            ('31000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000002',
             '30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000002',
             '20000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesInvoiceLines
            (CentralSalesInvoiceLineId, SourceBranchId, SourceRecordId, SalesInvoiceId, ProductId, ProductUnitId)
        VALUES
            ('41000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '40000000-0000-0000-0000-000000000001', '70000000-0000-0000-0000-000000000001',
             '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001'),
            ('41000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
             '40000000-0000-0000-0000-000000000002', '70000000-0000-0000-0000-000000000001',
             '10000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002'),
            ('41000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000002',
             '40000000-0000-0000-0000-000000000003', '70000000-0000-0000-0000-000000000002',
             '10000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesInvoiceBatchIssues
            (CentralSalesInvoiceBatchIssueId, SourceBranchId, SourceRecordId, SalesInvoiceLineId,
             InventoryBatchId, ProductId, ProductUnitId)
        VALUES
            ('81000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '80000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001',
             '30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001',
             '20000000-0000-0000-0000-000000000001'),
            ('81000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
             '80000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002',
             '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002'),
            ('81000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000002',
             '80000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000003',
             '30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000002',
             '20000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesReturnLines
            (CentralSalesReturnLineId, SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId)
        VALUES
            ('51000000-0000-0000-0000-000000000001', '90000000-0000-0000-0000-000000000001',
             '50000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001'),
            ('51000000-0000-0000-0000-000000000002', '90000000-0000-0000-0000-000000000001',
             '50000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002'),
            ('51000000-0000-0000-0000-000000000003', '90000000-0000-0000-0000-000000000001',
             '50000000-0000-0000-0000-000000000003', NULL);
        """;
}
