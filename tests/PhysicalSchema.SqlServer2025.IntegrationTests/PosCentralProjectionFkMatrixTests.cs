using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات F-46-02 لعلاقات إسقاطات POS المركزية حسب SourceBranchId وSourceRecordId.
/// تثبت وجود مصفوفة TD-32G §19 كاملة، ورفض ربط السجلات بفرع آخر، ومنع حذف السجلات المرجعية.
/// </summary>
public sealed class PosCentralProjectionFkMatrixTests
{
    [Fact]
    public async Task Central_Pos_History_Projection_Fk_Matrix_Is_Complete_Branch_Scoped_And_No_Action()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPosProjectionMatrix");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync("CREATE SCHEMA inventory;");
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(SchemaSql);
        await database.ExecuteAsync(SeedAndValidProjectionSql);

        var foreignKeys = await database.QueryAsync("""
            SELECT fk.name AS Name,
                   fk.delete_referential_action_desc AS DeleteAction,
                   fk.is_disabled AS IsDisabled,
                   fk.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys AS fk
            WHERE fk.name LIKE N'FK_TD32G_%'
            ORDER BY fk.name;
            """);
        Assert.Equal(ExpectedForeignKeyNames.OrderBy(x => x),
            foreignKeys.Select(x => Assert.IsType<string>(x["Name"])).OrderBy(x => x).ToArray());
        Assert.All(foreignKeys, row =>
        {
            Assert.Equal("NO_ACTION", row["DeleteAction"]?.ToString());
            Assert.Equal(false, row["IsDisabled"]);
            Assert.Equal(false, row["IsNotTrusted"]);
        });

        await AssertForeignKeyViolationAsync(database, """
            INSERT INTO sales.SalesInvoiceLines
                (RowId, SourceBranchId, SourceRecordId, SalesInvoiceId, ProductId, ProductUnitId)
            VALUES
                ('46000000-0000-0000-0000-000000000901',
                 '46000000-0000-0000-0000-000000000099',
                 '46000000-0000-0000-0000-000000000201',
                 '46000000-0000-0000-0000-000000000101',
                 '46000000-0000-0000-0000-000000000301',
                 '46000000-0000-0000-0000-000000000401');
            """);

        await AssertForeignKeyViolationAsync(database, """
            DELETE FROM sales.SalesInvoices
            WHERE SourceBranchId = '46000000-0000-0000-0000-000000000001'
              AND SourceRecordId = '46000000-0000-0000-0000-000000000101';
            """);
    }

    private static async Task AssertForeignKeyViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static readonly string[] ExpectedForeignKeyNames =
    [
        "FK_TD32G_CashDrawerTransactions_Shift",
        "FK_TD32G_CashDrawerReconciliations_Shift",
        "FK_TD32G_SalesInvoices_Shift",
        "FK_TD32G_SalesInvoiceLines_Invoice",
        "FK_TD32G_AttributeSnapshots_InvoiceLine",
        "FK_TD32G_Discounts_Invoice",
        "FK_TD32G_Discounts_InvoiceLine",
        "FK_TD32G_DiscountAllocations_DiscountInvoice",
        "FK_TD32G_DiscountAllocations_LineInvoice",
        "FK_TD32G_BatchIssues_InvoiceLineProductUnit",
        "FK_TD32G_BatchIssues_InventoryBatchProductUnit",
        "FK_TD32G_ComponentIssues_InvoiceLine",
        "FK_TD32G_ComponentIssues_InventoryBatchProductUnit",
        "FK_TD32G_ReturnBatchAllocations_ReturnLine",
        "FK_TD32G_ReturnBatchAllocations_BatchIssue",
        "FK_TD32G_ReturnBatchAllocations_ReturnLineOriginalLine",
        "FK_TD32G_ReturnBatchAllocations_BatchIssueOriginalLine",
        "FK_TD32G_PaymentAllocations_Invoice",
        "FK_TD32G_PaymentAllocations_PaymentTransaction",
        "FK_TD32G_CancellationRequests_Invoice",
        "FK_TD32G_Returns_OriginalInvoice",
        "FK_TD32G_ReturnLines_Return",
        "FK_TD32G_ReturnLines_OriginalInvoiceLine",
        "FK_TD32G_ReturnBatchAllocations_ReturnLineSource",
        "FK_TD32G_ReturnBatchAllocations_BatchIssueSource",
        "FK_TD32G_ReturnInspections_ReturnLine",
        "FK_TD32G_ReturnDispositions_ReturnLine",
        "FK_TD32G_ReturnDispositions_InventoryMovement",
        "FK_TD32G_ReturnDispositions_InventoryQuarantine",
        "FK_TD32G_ReturnDispositions_DisposalRequest",
        "FK_TD32G_ExchangeLinks_Return",
        "FK_TD32G_ExchangeLinks_ReplacementInvoice"
    ];

    private const string SchemaSql = """
        CREATE TABLE sales.CashierShifts
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_Shifts_Source UNIQUE (SourceBranchId, SourceRecordId)
        );
        CREATE TABLE sales.SalesInvoices
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CashierShiftId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_Invoices_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_TD32G_SalesInvoices_Shift FOREIGN KEY (SourceBranchId, CashierShiftId)
                REFERENCES sales.CashierShifts(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesInvoiceLines
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_InvoiceLines_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT UQ_TD32G_InvoiceLines_Invoice UNIQUE (SourceBranchId, SourceRecordId, SalesInvoiceId),
            CONSTRAINT UQ_TD32G_InvoiceLines_ProductUnit UNIQUE (SourceBranchId, SourceRecordId, ProductId, ProductUnitId),
            CONSTRAINT FK_TD32G_SalesInvoiceLines_Invoice FOREIGN KEY (SourceBranchId, SalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.CashDrawerTransactions
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            CashierShiftId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_CashDrawerTransactions_Shift FOREIGN KEY (SourceBranchId, CashierShiftId)
                REFERENCES sales.CashierShifts(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.CashDrawerReconciliations
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            CashierShiftId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_CashDrawerReconciliations_Shift FOREIGN KEY (SourceBranchId, CashierShiftId)
                REFERENCES sales.CashierShifts(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesInvoiceLineAttributeSnapshots
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_AttributeSnapshots_InvoiceLine FOREIGN KEY (SourceBranchId, SalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesInvoiceDiscounts
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NULL,
            CONSTRAINT UQ_TD32G_Discounts_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT UQ_TD32G_Discounts_Invoice UNIQUE (SourceBranchId, SourceRecordId, SalesInvoiceId),
            CONSTRAINT FK_TD32G_Discounts_Invoice FOREIGN KEY (SourceBranchId, SalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_Discounts_InvoiceLine FOREIGN KEY (SourceBranchId, SalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesInvoiceDiscountLineAllocations
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesInvoiceDiscountId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_DiscountAllocations_DiscountInvoice FOREIGN KEY (SourceBranchId, SalesInvoiceDiscountId, SalesInvoiceId)
                REFERENCES sales.SalesInvoiceDiscounts(SourceBranchId, SourceRecordId, SalesInvoiceId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_DiscountAllocations_LineInvoice FOREIGN KEY (SourceBranchId, SalesInvoiceLineId, SalesInvoiceId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId, SalesInvoiceId) ON DELETE NO ACTION
        );
        CREATE TABLE inventory.InventoryBatches
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_InventoryBatches_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT UQ_TD32G_InventoryBatches_ProductUnit UNIQUE (SourceBranchId, SourceRecordId, ProductId, ProductUnitId)
        );
        CREATE TABLE sales.SalesInvoiceBatchIssues
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            ProductId uniqueidentifier NOT NULL,
            ProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_BatchIssues_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT UQ_TD32G_BatchIssues_InvoiceLine UNIQUE (SourceBranchId, SourceRecordId, SalesInvoiceLineId),
            CONSTRAINT FK_TD32G_BatchIssues_InvoiceLineProductUnit FOREIGN KEY (SourceBranchId, SalesInvoiceLineId, ProductId, ProductUnitId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_BatchIssues_InventoryBatchProductUnit FOREIGN KEY (SourceBranchId, InventoryBatchId, ProductId, ProductUnitId)
                REFERENCES inventory.InventoryBatches(SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.CompositeSaleComponentIssues
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesInvoiceLineId uniqueidentifier NOT NULL,
            InventoryBatchId uniqueidentifier NOT NULL,
            ComponentProductId uniqueidentifier NOT NULL,
            ComponentProductUnitId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_ComponentIssues_InvoiceLine FOREIGN KEY (SourceBranchId, SalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ComponentIssues_InventoryBatchProductUnit FOREIGN KEY (SourceBranchId, InventoryBatchId, ComponentProductId, ComponentProductUnitId)
                REFERENCES inventory.InventoryBatches(SourceBranchId, SourceRecordId, ProductId, ProductUnitId) ON DELETE NO ACTION
        );
        CREATE TABLE payments.PaymentTransactions
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_PaymentTransactions_Source UNIQUE (SourceBranchId, SourceRecordId)
        );
        CREATE TABLE sales.SalePaymentAllocations
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            PaymentTransactionId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_PaymentAllocations_Invoice FOREIGN KEY (SourceBranchId, SalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_PaymentAllocations_PaymentTransaction FOREIGN KEY (SourceBranchId, PaymentTransactionId)
                REFERENCES payments.PaymentTransactions(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.InvoiceCancellationRequests
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesInvoiceId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_CancellationRequests_Invoice FOREIGN KEY (SourceBranchId, SalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesReturns
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceId uniqueidentifier NULL,
            CONSTRAINT UQ_TD32G_Returns_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_TD32G_Returns_OriginalInvoice FOREIGN KEY (SourceBranchId, OriginalSalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesReturnLines
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            SalesReturnId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceLineId uniqueidentifier NULL,
            CONSTRAINT UQ_TD32G_ReturnLines_Source UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT UQ_TD32G_ReturnLines_OriginalLine UNIQUE (SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId),
            CONSTRAINT FK_TD32G_ReturnLines_Return FOREIGN KEY (SourceBranchId, SalesReturnId)
                REFERENCES sales.SalesReturns(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnLines_OriginalInvoiceLine FOREIGN KEY (SourceBranchId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesReturnBatchAllocations
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesReturnLineId uniqueidentifier NOT NULL,
            SalesInvoiceBatchIssueId uniqueidentifier NOT NULL,
            OriginalSalesInvoiceLineId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_ReturnBatchAllocations_ReturnLine FOREIGN KEY (SourceBranchId, SalesReturnLineId)
                REFERENCES sales.SalesReturnLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnBatchAllocations_BatchIssue FOREIGN KEY (SourceBranchId, SalesInvoiceBatchIssueId)
                REFERENCES sales.SalesInvoiceBatchIssues(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnBatchAllocations_ReturnLineOriginalLine FOREIGN KEY (SourceBranchId, SalesReturnLineId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesReturnLines(SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnBatchAllocations_BatchIssueOriginalLine FOREIGN KEY (SourceBranchId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)
                REFERENCES sales.SalesInvoiceBatchIssues(SourceBranchId, SourceRecordId, SalesInvoiceLineId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.SalesReturnInspections
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesReturnLineId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_ReturnInspections_ReturnLine FOREIGN KEY (SourceBranchId, SalesReturnLineId)
                REFERENCES sales.SalesReturnLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE inventory.InventoryMovements
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_InventoryMovements_Source UNIQUE (SourceBranchId, SourceRecordId)
        );
        CREATE TABLE inventory.InventoryQuarantines
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_InventoryQuarantines_Source UNIQUE (SourceBranchId, SourceRecordId)
        );
        CREATE TABLE inventory.InventoryDisposalRequests
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_TD32G_DisposalRequests_Source UNIQUE (SourceBranchId, SourceRecordId)
        );
        CREATE TABLE sales.SalesReturnDispositions
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesReturnLineId uniqueidentifier NOT NULL,
            InventoryMovementId uniqueidentifier NULL,
            InventoryQuarantineId uniqueidentifier NULL,
            InventoryDisposalRequestId uniqueidentifier NULL,
            CONSTRAINT FK_TD32G_ReturnDispositions_ReturnLine FOREIGN KEY (SourceBranchId, SalesReturnLineId)
                REFERENCES sales.SalesReturnLines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnDispositions_InventoryMovement FOREIGN KEY (SourceBranchId, InventoryMovementId)
                REFERENCES inventory.InventoryMovements(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnDispositions_InventoryQuarantine FOREIGN KEY (SourceBranchId, InventoryQuarantineId)
                REFERENCES inventory.InventoryQuarantines(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ReturnDispositions_DisposalRequest FOREIGN KEY (SourceBranchId, InventoryDisposalRequestId)
                REFERENCES inventory.InventoryDisposalRequests(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        CREATE TABLE sales.ExchangeLinks
        (
            RowId uniqueidentifier NOT NULL PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SalesReturnId uniqueidentifier NOT NULL,
            ReplacementSalesInvoiceId uniqueidentifier NOT NULL,
            CONSTRAINT FK_TD32G_ExchangeLinks_Return FOREIGN KEY (SourceBranchId, SalesReturnId)
                REFERENCES sales.SalesReturns(SourceBranchId, SourceRecordId) ON DELETE NO ACTION,
            CONSTRAINT FK_TD32G_ExchangeLinks_ReplacementInvoice FOREIGN KEY (SourceBranchId, ReplacementSalesInvoiceId)
                REFERENCES sales.SalesInvoices(SourceBranchId, SourceRecordId) ON DELETE NO ACTION
        );
        """;

    private const string SeedAndValidProjectionSql = """
        DECLARE @b uniqueidentifier = '46000000-0000-0000-0000-000000000001';
        DECLARE @shift uniqueidentifier = '46000000-0000-0000-0000-000000000011';
        DECLARE @invoice uniqueidentifier = '46000000-0000-0000-0000-000000000101';
        DECLARE @line uniqueidentifier = '46000000-0000-0000-0000-000000000201';
        DECLARE @product uniqueidentifier = '46000000-0000-0000-0000-000000000301';
        DECLARE @unit uniqueidentifier = '46000000-0000-0000-0000-000000000401';
        DECLARE @discount uniqueidentifier = '46000000-0000-0000-0000-000000000501';
        DECLARE @batch uniqueidentifier = '46000000-0000-0000-0000-000000000601';
        DECLARE @issue uniqueidentifier = '46000000-0000-0000-0000-000000000701';
        DECLARE @payment uniqueidentifier = '46000000-0000-0000-0000-000000000801';
        DECLARE @return uniqueidentifier = '46000000-0000-0000-0000-000000000901';
        DECLARE @returnLine uniqueidentifier = '46000000-0000-0000-0000-000000000902';

        INSERT INTO sales.CashierShifts VALUES ('46000000-0000-0000-0000-000000000010', @b, @shift);
        INSERT INTO sales.SalesInvoices VALUES ('46000000-0000-0000-0000-000000000100', @b, @invoice, @shift);
        INSERT INTO sales.SalesInvoiceLines VALUES ('46000000-0000-0000-0000-000000000200', @b, @line, @invoice, @product, @unit);
        INSERT INTO sales.CashDrawerTransactions VALUES ('46000000-0000-0000-0000-000000000020', @b, @shift);
        INSERT INTO sales.CashDrawerReconciliations VALUES ('46000000-0000-0000-0000-000000000021', @b, @shift);
        INSERT INTO sales.SalesInvoiceLineAttributeSnapshots VALUES ('46000000-0000-0000-0000-000000000202', @b, @line);
        INSERT INTO sales.SalesInvoiceDiscounts VALUES ('46000000-0000-0000-0000-000000000500', @b, @discount, @invoice, @line);
        INSERT INTO sales.SalesInvoiceDiscountLineAllocations VALUES ('46000000-0000-0000-0000-000000000510', @b, @discount, @line, @invoice);
        INSERT INTO inventory.InventoryBatches VALUES ('46000000-0000-0000-0000-000000000600', @b, @batch, @product, @unit);
        INSERT INTO sales.SalesInvoiceBatchIssues VALUES ('46000000-0000-0000-0000-000000000700', @b, @issue, @line, @batch, @product, @unit);
        INSERT INTO sales.CompositeSaleComponentIssues VALUES ('46000000-0000-0000-0000-000000000710', @b, @line, @batch, @product, @unit);
        INSERT INTO payments.PaymentTransactions VALUES ('46000000-0000-0000-0000-000000000800', @b, @payment);
        INSERT INTO sales.SalePaymentAllocations VALUES ('46000000-0000-0000-0000-000000000810', @b, @invoice, @payment);
        INSERT INTO sales.InvoiceCancellationRequests VALUES ('46000000-0000-0000-0000-000000000820', @b, @invoice);
        INSERT INTO sales.SalesReturns VALUES ('46000000-0000-0000-0000-000000000900', @b, @return, @invoice);
        INSERT INTO sales.SalesReturnLines VALUES ('46000000-0000-0000-0000-000000000910', @b, @returnLine, @return, @line);
        INSERT INTO sales.SalesReturnBatchAllocations VALUES ('46000000-0000-0000-0000-000000000920', @b, @returnLine, @issue, @line);
        INSERT INTO sales.SalesReturnInspections VALUES ('46000000-0000-0000-0000-000000000930', @b, @returnLine);
        INSERT INTO inventory.InventoryMovements VALUES ('46000000-0000-0000-0000-000000000940', @b, '46000000-0000-0000-0000-000000000941');
        INSERT INTO inventory.InventoryQuarantines VALUES ('46000000-0000-0000-0000-000000000950', @b, '46000000-0000-0000-0000-000000000951');
        INSERT INTO inventory.InventoryDisposalRequests VALUES ('46000000-0000-0000-0000-000000000960', @b, '46000000-0000-0000-0000-000000000961');
        INSERT INTO sales.SalesReturnDispositions VALUES
            ('46000000-0000-0000-0000-000000000970', @b, @returnLine,
             '46000000-0000-0000-0000-000000000941',
             '46000000-0000-0000-0000-000000000951',
             '46000000-0000-0000-0000-000000000961');
        INSERT INTO sales.ExchangeLinks VALUES ('46000000-0000-0000-0000-000000000980', @b, @return, @invoice);
        """;
}
