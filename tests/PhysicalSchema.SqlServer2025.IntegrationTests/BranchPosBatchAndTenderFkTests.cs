using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لقيود الفرع المعتمدة في F-46-05 وF-46-06.
/// </summary>
public sealed class BranchPosBatchAndTenderFkTests
{
    [Fact]
    public async Task Branch_Batch_Issues_Must_Match_Invoice_And_Batch_Product_Unit_Tuples()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosBatchFk");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(BranchSchemaSql);
        await database.ExecuteAsync(BranchSeedSql);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesInvoiceBatchIssues
                (SalesInvoiceBatchIssueId, SalesInvoiceLineId, InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('80000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001',
                 '20000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesInvoiceBatchIssues
                (SalesInvoiceBatchIssueId, SalesInvoiceLineId, InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('80000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001',
                 '20000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesInvoiceBatchIssues
                (SalesInvoiceBatchIssueId, SalesInvoiceLineId, InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('80000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
                 '20000000-0000-0000-0000-000000000002');
            """);

        await database.ExecuteAsync("""
            INSERT INTO sales.CompositeSaleComponentIssues
                (CompositeSaleComponentIssueId, SalesInvoiceLineId, ComponentProductId, ComponentProductUnitId, InventoryBatchId)
            VALUES
                ('81000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001',
                 '10000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002',
                 '30000000-0000-0000-0000-000000000002');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.CompositeSaleComponentIssues
                (CompositeSaleComponentIssueId, SalesInvoiceLineId, ComponentProductId, ComponentProductUnitId, InventoryBatchId)
            VALUES
                ('81000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001',
                 '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000002');
            """);
    }

    [Fact]
    public async Task Branch_Return_Batch_Allocation_Must_Use_The_Exact_Original_Invoice_Line()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosReturnFk");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(BranchSchemaSql);
        await database.ExecuteAsync(BranchSeedSql);
        await database.ExecuteAsync("""
            INSERT INTO sales.SalesInvoiceBatchIssues
                (SalesInvoiceBatchIssueId, SalesInvoiceLineId, InventoryBatchId, ProductId, ProductUnitId)
            VALUES
                ('80000000-0000-0000-0000-000000000011', '40000000-0000-0000-0000-000000000001',
                 '30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001',
                 '20000000-0000-0000-0000-000000000001'),
                ('80000000-0000-0000-0000-000000000012', '40000000-0000-0000-0000-000000000002',
                 '30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
                 '20000000-0000-0000-0000-000000000002');
            """);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesReturnBatchAllocations
                (SalesReturnBatchAllocationId, SalesReturnLineId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('82000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000011', '40000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnBatchAllocations
                (SalesReturnBatchAllocationId, SalesReturnLineId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('82000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000001',
                 '80000000-0000-0000-0000-000000000012', '40000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesReturnBatchAllocations
                (SalesReturnBatchAllocationId, SalesReturnLineId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
            VALUES
                ('82000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000003',
                 '80000000-0000-0000-0000-000000000011', '40000000-0000-0000-0000-000000000001');
            """);
    }

    [Fact]
    public async Task Branch_Tender_Allocation_Must_Reference_A_Local_Payment_Transaction()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosTenderFk");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(BranchSchemaSql);
        await database.ExecuteAsync(BranchSeedSql);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SalesInvoiceId, PaymentTransactionId)
            VALUES
                ('83000000-0000-0000-0000-000000000001', '70000000-0000-0000-0000-000000000001',
                 '60000000-0000-0000-0000-000000000001');
            """);

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SalesInvoiceId, PaymentTransactionId)
            VALUES
                ('83000000-0000-0000-0000-000000000002', '70000000-0000-0000-0000-000000000001',
                 '60000000-0000-0000-0000-000000000099');
            """);

        var notNullException = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync("""
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SalesInvoiceId, PaymentTransactionId)
            VALUES
                ('83000000-0000-0000-0000-000000000003', '70000000-0000-0000-0000-000000000001', NULL);
            """));
        Assert.Equal(515, notNullException.Number);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM payments.PaymentTransactions
            WHERE PaymentTransactionId = '60000000-0000-0000-0000-000000000001';
            """);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private const string BranchSchemaSql = """
        CREATE TABLE inventory.InventoryBatches
        (
            InventoryBatchId uniqueidentifier NOT NULL CONSTRAINT PK_InventoryBatches PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_InventoryBatches_Batch_Product_Unit UNIQUE (InventoryBatchId, ProductId, ProductUnitId)
        );

        CREATE TABLE sales.SalesInvoiceLines
        (
            SalesInvoiceLineId uniqueidentifier NOT NULL CONSTRAINT PK_SalesInvoiceLines PRIMARY KEY,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesInvoiceLines_Line_Product_Unit UNIQUE (SalesInvoiceLineId, ProductId, ProductUnitId)
        );

        CREATE TABLE sales.SalesInvoices
        (
            SalesInvoiceId uniqueidentifier NOT NULL CONSTRAINT PK_SalesInvoices PRIMARY KEY
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY
        );

        CREATE TABLE sales.SalesInvoiceBatchIssues
        (
            SalesInvoiceBatchIssueId uniqueidentifier NOT NULL CONSTRAINT PK_SalesInvoiceBatchIssues PRIMARY KEY,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT AK_SalesInvoiceBatchIssues_Issue_InvoiceLine UNIQUE (SalesInvoiceBatchIssueId, SalesInvoiceLineId),
            CONSTRAINT FK_SalesInvoiceBatchIssues_InvoiceLine_Product_Unit
                FOREIGN KEY (SalesInvoiceLineId, ProductId, ProductUnitId)
                REFERENCES sales.SalesInvoiceLines (SalesInvoiceLineId, ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesInvoiceBatchIssues_Batch_Product_Unit
                FOREIGN KEY (InventoryBatchId, ProductId, ProductUnitId)
                REFERENCES inventory.InventoryBatches (InventoryBatchId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.CompositeSaleComponentIssues
        (
            CompositeSaleComponentIssueId uniqueidentifier NOT NULL CONSTRAINT PK_CompositeSaleComponentIssues PRIMARY KEY,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            ComponentProductId uniqueidentifier NOT NULL,
            ComponentProductUnitId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            CONSTRAINT FK_CompositeSaleComponentIssues_InvoiceLine
                FOREIGN KEY (SalesInvoiceLineId) REFERENCES sales.SalesInvoiceLines (SalesInvoiceLineId) ON DELETE NO ACTION,
            CONSTRAINT FK_CompositeSaleComponentIssues_Batch_Product_Unit
                FOREIGN KEY (InventoryBatchId, ComponentProductId, ComponentProductUnitId)
                REFERENCES inventory.InventoryBatches (InventoryBatchId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalesReturnLines
        (
            SalesReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_SalesReturnLines PRIMARY KEY,
            OriginalSalesInvoiceLineId uniqueidentifier NULL,
            CONSTRAINT AK_SalesReturnLines_Line_OriginalInvoiceLine UNIQUE (SalesReturnLineId, OriginalSalesInvoiceLineId),
            CONSTRAINT FK_SalesReturnLines_OriginalInvoiceLine
                FOREIGN KEY (OriginalSalesInvoiceLineId) REFERENCES sales.SalesInvoiceLines (SalesInvoiceLineId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalesReturnBatchAllocations
        (
            SalesReturnBatchAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_SalesReturnBatchAllocations PRIMARY KEY,
            SalesReturnLineId uniqueidentifier NOT NULL,
            SalesInvoiceBatchIssueId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceLineId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SalesReturnBatchAllocations_ReturnLine_OriginalInvoiceLine
                FOREIGN KEY (SalesReturnLineId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesReturnLines (SalesReturnLineId, OriginalSalesInvoiceLineId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalesReturnBatchAllocations_BatchIssue_OriginalInvoiceLine
                FOREIGN KEY (SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceBatchIssues (SalesInvoiceBatchIssueId, SalesInvoiceLineId) ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalePaymentAllocations
        (
            SalePaymentAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_SalePaymentAllocations PRIMARY KEY,
            SalesInvoiceId uniqueidentifier NOT NULL,
            PaymentTransactionId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SalePaymentAllocations_Invoice
                FOREIGN KEY (SalesInvoiceId) REFERENCES sales.SalesInvoices (SalesInvoiceId) ON DELETE NO ACTION,
            CONSTRAINT FK_SalePaymentAllocations_PaymentTransaction
                FOREIGN KEY (PaymentTransactionId) REFERENCES payments.PaymentTransactions (PaymentTransactionId) ON DELETE NO ACTION
        );
        """;

    private const string BranchSeedSql = """
        INSERT INTO inventory.InventoryBatches (InventoryBatchId, ProductId, ProductUnitId)
        VALUES
            ('30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001'),
            ('30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesInvoiceLines (SalesInvoiceLineId, ProductId, ProductUnitId)
        VALUES
            ('40000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001'),
            ('40000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002');

        INSERT INTO sales.SalesInvoices (SalesInvoiceId)
        VALUES ('70000000-0000-0000-0000-000000000001');

        INSERT INTO payments.PaymentTransactions (PaymentTransactionId)
        VALUES ('60000000-0000-0000-0000-000000000001');

        INSERT INTO sales.SalesReturnLines (SalesReturnLineId, OriginalSalesInvoiceLineId)
        VALUES
            ('50000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001'),
            ('50000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000002'),
            ('50000000-0000-0000-0000-000000000003', NULL);
        """;
}
