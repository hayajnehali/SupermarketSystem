using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات عقد SQL Server 2025 لهوية مصدر الفروع في Central لجداول الدفعات والاستردادات
/// وقيود FK المركبة، وللمطابقة الاختيارية بين سطر التسوية ومعامل الدفع المركزي (F-47-02/F-47-03).
/// </summary>
public sealed class CentralPaymentTenderAndReconciliationFkTests
{
    [Fact]
    public async Task Refund_Tender_Allocation_Must_Reference_Exact_Branch_Scoped_Refund_And_Tender()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundTenderProjection");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentTransactions
            (
                PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
                SourceBranchId uniqueidentifier NOT NULL,
                SourceRecordId uniqueidentifier NOT NULL,
                CONSTRAINT AK_PaymentTransactions_SourceBranch_SourceRecord
                    UNIQUE (SourceBranchId, SourceRecordId)
            );

            CREATE TABLE payments.Refunds
            (
                RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
                SourceBranchId uniqueidentifier NOT NULL,
                SourceRecordId uniqueidentifier NOT NULL,
                CONSTRAINT AK_Refunds_SourceBranch_SourceRecord
                    UNIQUE (SourceBranchId, SourceRecordId)
            );

            CREATE TABLE payments.RefundTenderAllocations
            (
                RefundTenderAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_RefundTenderAllocations PRIMARY KEY,
                SourceBranchId uniqueidentifier NOT NULL,
                SourceRecordId uniqueidentifier NOT NULL,
                RefundId uniqueidentifier NOT NULL,
                OriginalPaymentTransactionId uniqueidentifier NOT NULL,
                AllocatedRefundAmount decimal(18,3) NOT NULL,
                CONSTRAINT AK_RefundTenderAllocations_SourceBranch_SourceRecord
                    UNIQUE (SourceBranchId, SourceRecordId),
                CONSTRAINT AK_RefundTenderAllocations_Refund_Tender
                    UNIQUE (SourceBranchId, RefundId, OriginalPaymentTransactionId),
                CONSTRAINT CK_RefundTenderAllocations_AllocatedRefundAmount_Positive
                    CHECK (AllocatedRefundAmount > 0),
                CONSTRAINT FK_RefundTenderAllocations_Refunds
                    FOREIGN KEY (SourceBranchId, RefundId)
                    REFERENCES payments.Refunds (SourceBranchId, SourceRecordId)
                    ON DELETE NO ACTION,
                CONSTRAINT FK_RefundTenderAllocations_PaymentTransactions
                    FOREIGN KEY (SourceBranchId, OriginalPaymentTransactionId)
                    REFERENCES payments.PaymentTransactions (SourceBranchId, SourceRecordId)
                    ON DELETE NO ACTION
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceBranchId, SourceRecordId)
            VALUES
                ('95000000-0000-0000-0000-000000000001', '95000000-0000-0000-0000-000000000010', '95000000-0000-0000-0000-000000000101'),
                ('95000000-0000-0000-0000-000000000002', '95000000-0000-0000-0000-000000000020', '95000000-0000-0000-0000-000000000102'),
                ('95000000-0000-0000-0000-000000000003', '95000000-0000-0000-0000-000000000010', '95000000-0000-0000-0000-000000000103');

            INSERT INTO payments.Refunds (RefundId, SourceBranchId, SourceRecordId)
            VALUES
                ('95000000-0000-0000-0000-000000000201', '95000000-0000-0000-0000-000000000010', '95000000-0000-0000-0000-000000000201'),
                ('95000000-0000-0000-0000-000000000202', '95000000-0000-0000-0000-000000000020', '95000000-0000-0000-0000-000000000202');

            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, SourceBranchId, SourceRecordId, RefundId, OriginalPaymentTransactionId, AllocatedRefundAmount)
            VALUES
                ('95000000-0000-0000-0000-000000000301', '95000000-0000-0000-0000-000000000010', '95000000-0000-0000-0000-000000000301',
                 '95000000-0000-0000-0000-000000000201', '95000000-0000-0000-0000-000000000101', 5.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, SourceBranchId, SourceRecordId, RefundId, OriginalPaymentTransactionId, AllocatedRefundAmount)
            VALUES ('95000000-0000-0000-0000-000000000302', '95000000-0000-0000-0000-000000000010',
                    '95000000-0000-0000-0000-000000000302', '95000000-0000-0000-0000-000000000202',
                    '95000000-0000-0000-0000-000000000101', 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, SourceBranchId, SourceRecordId, RefundId, OriginalPaymentTransactionId, AllocatedRefundAmount)
            VALUES ('95000000-0000-0000-0000-000000000303', '95000000-0000-0000-0000-000000000010',
                    '95000000-0000-0000-0000-000000000303', '95000000-0000-0000-0000-000000000201',
                    '95000000-0000-0000-0000-000000000102', 1.000);
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, SourceBranchId, SourceRecordId, RefundId, OriginalPaymentTransactionId, AllocatedRefundAmount)
            VALUES ('95000000-0000-0000-0000-000000000304', '95000000-0000-0000-0000-000000000010',
                    '95000000-0000-0000-0000-000000000304', '95000000-0000-0000-0000-000000000201',
                    '95000000-0000-0000-0000-000000000101', 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, SourceBranchId, SourceRecordId, RefundId, OriginalPaymentTransactionId, AllocatedRefundAmount)
            VALUES ('95000000-0000-0000-0000-000000000305', '95000000-0000-0000-0000-000000000010',
                    '95000000-0000-0000-0000-000000000305', '95000000-0000-0000-0000-000000000201',
                    '95000000-0000-0000-0000-000000000103', 0.000);
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.Refunds
            WHERE RefundId = '95000000-0000-0000-0000-000000000201';
            """);
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentTransactions
            WHERE PaymentTransactionId = '95000000-0000-0000-0000-000000000001';
            """);
    }

    [Fact]
    public async Task Reconciliation_Line_May_Be_Unmatched_Or_Reference_Only_A_Central_Payment()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentReconciliationFk");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentTransactions
            (
                PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_ReconciliationPaymentTransactions PRIMARY KEY
            );

            CREATE TABLE payments.PaymentReconciliations
            (
                PaymentReconciliationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliations PRIMARY KEY
            );

            CREATE TABLE payments.PaymentReconciliationLines
            (
                PaymentReconciliationLineId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliationLines PRIMARY KEY,
                PaymentReconciliationId uniqueidentifier NOT NULL,
                PaymentTransactionId uniqueidentifier NULL,
                CONSTRAINT FK_PaymentReconciliationLines_Reconciliations
                    FOREIGN KEY (PaymentReconciliationId)
                    REFERENCES payments.PaymentReconciliations (PaymentReconciliationId)
                    ON DELETE NO ACTION,
                CONSTRAINT FK_PaymentReconciliationLines_PaymentTransactions
                    FOREIGN KEY (PaymentTransactionId)
                    REFERENCES payments.PaymentTransactions (PaymentTransactionId)
                    ON DELETE NO ACTION
            );

            INSERT INTO payments.PaymentTransactions (PaymentTransactionId)
            VALUES ('96000000-0000-0000-0000-000000000001');
            INSERT INTO payments.PaymentReconciliations (PaymentReconciliationId)
            VALUES ('96000000-0000-0000-0000-000000000010');

            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, PaymentReconciliationId, PaymentTransactionId)
            VALUES
                ('96000000-0000-0000-0000-000000000101', '96000000-0000-0000-0000-000000000010', NULL),
                ('96000000-0000-0000-0000-000000000102', '96000000-0000-0000-0000-000000000010', '96000000-0000-0000-0000-000000000001');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, PaymentReconciliationId, PaymentTransactionId)
            VALUES ('96000000-0000-0000-0000-000000000103', '96000000-0000-0000-0000-000000000010',
                    '96000000-0000-0000-0000-000000000099');
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentTransactions
            WHERE PaymentTransactionId = '96000000-0000-0000-0000-000000000001';
            """);
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentReconciliations
            WHERE PaymentReconciliationId = '96000000-0000-0000-0000-000000000010';
            """);
    }

    // SQL Server reports both CHECK and FK constraint violations as error 547; the helper name
    // reflects that it asserts either kind of named-constraint rejection, not only CHECK.
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Contains(exception.Number, new[] { 2601, 2627 });
    }

    private static async Task AssertDeleteBlockedAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
