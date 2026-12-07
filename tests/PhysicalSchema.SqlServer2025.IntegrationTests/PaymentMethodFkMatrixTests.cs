using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات عقد SQL Server 2025 لمصفوفة علاقات وسيلة الدفع في المركز والفروع (F-47-01):
/// كل استهلاك لـ PaymentMethodId يمرّ عبر FK محلي NO ACTION داخل قواعده،
/// والمصفوفة المركزية تشمل التوزيعات المركبة لسجلات POS المزامنة،
/// وقرار استثناء طريقة الاسترداد فريد لكل طلب ويُنشأ في المركز فقط.
/// كل اختبار ينشئ قاعدة مؤقتة بـ DDL داخلي مستقل ولا يمس عقود الدفع المشتركة.
/// </summary>
public sealed class PaymentMethodFkMatrixTests
{
    private const string CentralMethodMatrixSchema = """
        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY,
            MethodType tinyint NOT NULL
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            PaymentMethodId uniqueidentifier NOT NULL,
            CONSTRAINT AK_PaymentTransactions_SourceBranch_SourceRecord
                UNIQUE (SourceBranchId, SourceRecordId),
            CONSTRAINT FK_PaymentTransactions_PaymentMethods
                FOREIGN KEY (PaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            RefundPaymentMethodId uniqueidentifier NULL,
            CONSTRAINT FK_Refunds_PaymentMethods
                FOREIGN KEY (RefundPaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionRequests
        (
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionRequests PRIMARY KEY,
            RequestedRefundMethodId uniqueidentifier NOT NULL,
            CONSTRAINT FK_RefundMethodExceptionRequests_PaymentMethods
                FOREIGN KEY (RequestedRefundMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionDecisions
        (
            RefundMethodExceptionDecisionId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionDecisions PRIMARY KEY,
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL,
            ApprovedRefundMethodId uniqueidentifier NULL,
            CONSTRAINT UQ_RefundMethodExceptionDecisions_Request
                UNIQUE (RefundMethodExceptionRequestId),
            CONSTRAINT FK_RefundMethodExceptionDecisions_RefundMethodExceptionRequests
                FOREIGN KEY (RefundMethodExceptionRequestId)
                REFERENCES payments.RefundMethodExceptionRequests (RefundMethodExceptionRequestId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_RefundMethodExceptionDecisions_PaymentMethods
                FOREIGN KEY (ApprovedRefundMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalePaymentAllocations
        (
            SalePaymentAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_SalePaymentAllocations PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            PaymentTransactionId uniqueidentifier NOT NULL,
            PaymentMethodId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SalePaymentAllocations_PaymentTransactions
                FOREIGN KEY (SourceBranchId, PaymentTransactionId)
                REFERENCES payments.PaymentTransactions (SourceBranchId, SourceRecordId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_SalePaymentAllocations_PaymentMethods
                FOREIGN KEY (PaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );
        """;

    private const string BranchMethodMatrixSchema = """
        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY,
            MethodType tinyint NOT NULL,
            PaymentProviderAccountId uniqueidentifier NULL
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            PaymentMethodId uniqueidentifier NOT NULL,
            CONSTRAINT FK_PaymentTransactions_PaymentMethods
                FOREIGN KEY (PaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            RefundPaymentMethodId uniqueidentifier NULL,
            CONSTRAINT FK_Refunds_PaymentMethods
                FOREIGN KEY (RefundPaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionRequests
        (
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionRequests PRIMARY KEY,
            RequestedRefundMethodId uniqueidentifier NOT NULL,
            CONSTRAINT FK_RefundMethodExceptionRequests_PaymentMethods
                FOREIGN KEY (RequestedRefundMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );

        CREATE TABLE sales.SalePaymentAllocations
        (
            SalePaymentAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_SalePaymentAllocations PRIMARY KEY,
            PaymentTransactionId uniqueidentifier NOT NULL,
            PaymentMethodId uniqueidentifier NOT NULL,
            CONSTRAINT FK_SalePaymentAllocations_PaymentTransactions
                FOREIGN KEY (PaymentTransactionId)
                REFERENCES payments.PaymentTransactions (PaymentTransactionId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_SalePaymentAllocations_PaymentMethods
                FOREIGN KEY (PaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION
        );
        """;

    /// <summary>
    /// المصفوفة المركزية: المعاملات والقرارات وسجلات POS المزامنة وكل أنواع الاسترداد
    /// تقبل وسيلة دفع حقيقية وتُرفض عند وسيلة مجهولة أو محذوفة، والتوزيع المركّب
    /// يتحقق من فرع المصدر معًا ولا يقبل معاملًا لفرع آخر.
    /// </summary>
    [Fact]
    public async Task Central_Payment_Method_Fk_Matrix_Accepts_Real_Methods_And_Rejects_Unknown_Or_Deleted_Ones()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentMethodMatrix");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(CentralMethodMatrixSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType)
            VALUES
                ('c1000000-0000-0000-0000-000000000001', 1),
                ('c1000000-0000-0000-0000-000000000002', 2);

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceBranchId, SourceRecordId, PaymentMethodId)
            VALUES
                ('c1000000-0000-0000-0000-000000000010', 'c1000000-0000-0000-0000-0000000000f0',
                 'c1000000-0000-0000-0000-000000000010', 'c1000000-0000-0000-0000-000000000001');

            INSERT INTO payments.Refunds (RefundId, RefundPaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-000000000020', 'c1000000-0000-0000-0000-000000000001');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestedRefundMethodId)
            VALUES
                ('c1000000-0000-0000-0000-000000000030', 'c1000000-0000-0000-0000-000000000001'),
                ('c1000000-0000-0000-0000-000000000031', 'c1000000-0000-0000-0000-000000000001');

            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, RefundMethodExceptionRequestId, ApprovedRefundMethodId)
            VALUES ('c1000000-0000-0000-0000-000000000040', 'c1000000-0000-0000-0000-000000000030',
                    'c1000000-0000-0000-0000-000000000001');

            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SourceBranchId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-000000000050', 'c1000000-0000-0000-0000-0000000000f0',
                    'c1000000-0000-0000-0000-000000000010', 'c1000000-0000-0000-0000-000000000002');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceBranchId, SourceRecordId, PaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f1', 'c1000000-0000-0000-0000-0000000000f0',
                    'c1000000-0000-0000-0000-0000000000f1', 'c1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.Refunds (RefundId, RefundPaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f2', 'c1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestedRefundMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f3', 'c1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, RefundMethodExceptionRequestId, ApprovedRefundMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f4', 'c1000000-0000-0000-0000-000000000031',
                    'c1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SourceBranchId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f5', 'c1000000-0000-0000-0000-0000000000f0',
                    'c1000000-0000-0000-0000-000000000010', 'c1000000-0000-0000-0000-0000000000fe');
            """);

        // المصفوفة المركبة (SourceBranchId, PaymentTransactionId) تتحقق من الفرع معًا.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, SourceBranchId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c1000000-0000-0000-0000-0000000000f6', 'c1000000-0000-0000-0000-0000000000f1',
                    'c1000000-0000-0000-0000-000000000010', 'c1000000-0000-0000-0000-000000000002');
            """);

        // NO ACTION: حذف وسيلة الدفع محجوب ما دام لها مستهلك في أي جدول.
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentMethods WHERE PaymentMethodId = 'c1000000-0000-0000-0000-000000000001';
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentMethods WHERE PaymentMethodId = 'c1000000-0000-0000-0000-000000000002';
            """);
    }

    /// <summary>
    /// قرار استثناء طريقة الاسترداد فريد لكل طلب (مفتاح مركّب FK في TD-32H §16.2):
    /// قرار ثانٍ للطلب نفسه يُرفض بـ2627، وقرار لطلب مجهول يُرفض بـ547،
    /// وحذف الطلب له قرار محجوب بـ547.
    /// </summary>
    [Fact]
    public async Task Central_Refund_Exception_Decision_Is_Unique_Per_Request_And_References_Its_Request()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundDecisionUniquePerRequest");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(CentralMethodMatrixSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType)
            VALUES ('c2000000-0000-0000-0000-000000000001', 1);

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestedRefundMethodId)
            VALUES
                ('c2000000-0000-0000-0000-000000000010', 'c2000000-0000-0000-0000-000000000001'),
                ('c2000000-0000-0000-0000-000000000011', 'c2000000-0000-0000-0000-000000000001');

            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, RefundMethodExceptionRequestId, ApprovedRefundMethodId)
            VALUES ('c2000000-0000-0000-0000-000000000020', 'c2000000-0000-0000-0000-000000000010', NULL);
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, RefundMethodExceptionRequestId, ApprovedRefundMethodId)
            VALUES ('c2000000-0000-0000-0000-000000000021', 'c2000000-0000-0000-0000-000000000010', NULL);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, RefundMethodExceptionRequestId, ApprovedRefundMethodId)
            VALUES ('c2000000-0000-0000-0000-000000000022', 'c2000000-0000-0000-0000-0000000000fe', NULL);
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.RefundMethodExceptionRequests
            WHERE RefundMethodExceptionRequestId = 'c2000000-0000-0000-0000-000000000010';
            """);
    }

    /// <summary>
    /// مصفوفة الفروع محلية بالكامل: كل استهلاك لوسيلة الدفع يمرّ عبر FK محلي،
    /// وحقل PaymentProviderAccountId على وسيلة الدفع هوية ارتباطية بلا FK وبلا جدول حساب مزوّد محلي،
    /// وجدول قرار الاستثناء غير موجود في Branch لأنه صلاحية المركز فقط.
    /// </summary>
    [Fact]
    public async Task Branch_Payment_Method_Fk_Matrix_Is_Branch_Local_Without_Provider_Account_Or_Decision_Table()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentMethodMatrix");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(BranchMethodMatrixSchema);

        // هوية ارتباطية بلا FK: لا يوجد جدول حساب مزوّد محلي، ومعرّف عشوائي يُقبل على الوسيلة.
        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, PaymentProviderAccountId)
            VALUES ('c3000000-0000-0000-0000-000000000001', 1, 'c3000000-0000-0000-0000-0000000000ee');
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentTransactions (PaymentTransactionId, PaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-000000000010', 'c3000000-0000-0000-0000-000000000001');

            INSERT INTO payments.Refunds (RefundId, RefundPaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-000000000020', 'c3000000-0000-0000-0000-000000000001');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestedRefundMethodId)
            VALUES ('c3000000-0000-0000-0000-000000000030', 'c3000000-0000-0000-0000-000000000001');

            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-000000000040', 'c3000000-0000-0000-0000-000000000010',
                    'c3000000-0000-0000-0000-000000000001');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions (PaymentTransactionId, PaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-0000000000f1', 'c3000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.Refunds (RefundId, RefundPaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-0000000000f2', 'c3000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestedRefundMethodId)
            VALUES ('c3000000-0000-0000-0000-0000000000f3', 'c3000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-0000000000f4', 'c3000000-0000-0000-0000-000000000010',
                    'c3000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO sales.SalePaymentAllocations
                (SalePaymentAllocationId, PaymentTransactionId, PaymentMethodId)
            VALUES ('c3000000-0000-0000-0000-0000000000f5', 'c3000000-0000-0000-0000-0000000000fe',
                    'c3000000-0000-0000-0000-000000000001');
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentMethods WHERE PaymentMethodId = 'c3000000-0000-0000-0000-000000000001';
            """);

        var catalog = await database.QueryAsync("""
            SELECT
                ObjectName = o.name,
                ForeignKeyName = fk.name
            FROM sys.foreign_keys fk
            JOIN sys.tables t ON t.object_id = fk.parent_object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            JOIN sys.objects o ON o.object_id = t.object_id
            WHERE s.name = 'payments' AND t.name = 'PaymentMethods';
            """);

        // وسيلة الدفع في Branch لا تملك أي FK: حساب المزوّد هوية ارتباط فقط بلا جدول محلي يُستهدف.
        Assert.Empty(catalog);

        var providerAccounts = await database.QueryAsync("""
            SELECT COUNT(*) AS TableCount
            FROM sys.tables
            WHERE name = 'PaymentProviderAccounts' AND schema_id = SCHEMA_ID('payments');
            """);

        Assert.Equal(0, Convert.ToInt32(providerAccounts.Single()["TableCount"]));

        var decisions = await database.QueryAsync("""
            SELECT COUNT(*) AS TableCount
            FROM sys.tables
            WHERE name = 'RefundMethodExceptionDecisions' AND schema_id = SCHEMA_ID('payments');
            """);

        // قرار استثناء طريقة الاسترداد صلاحية مركزية فقط: لا جدول له في Branch.
        Assert.Equal(0, Convert.ToInt32(decisions.Single()["TableCount"]));
    }

    // SQL Server يعيد الخطأ 547 لانتهاك CHECK أو FOREIGN KEY أو PRIMARY KEY/UNIQUE المعلنة.
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    // انتهاك قيد التفرد المعلن: SQL Server يعيد 2601 (فهرس فريد) أو 2627 (قيد UNIQUE).
    private static async Task AssertUniqueViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Contains(exception.Number, new[] { 2601, 2627 });
    }

    // حذف أصل له أبناء: NO ACTION يعيد 547 دون cascade أو set null.
    private static async Task AssertDeleteBlockedAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
