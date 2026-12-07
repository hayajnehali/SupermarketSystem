using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات عقد SQL Server 2025 لعلاقات الاسترداد في الفروع والمركز:
/// مصدر الفاتورة المحلية في Branch (TD-32H §17.1)، وقيود RefundLines و
/// تفرد تخصيصات النقدية (TD-32H §17.3)، وهوية المصدر المركزية ومفتاح
/// RefundLines المركّب (TD-32H §15.1/§17.3)، إضافة إلى إثبات أن
/// RefundExecutions.RefundId وRefundMethodExceptionRequests.RefundId هويات
/// ارتباطية بلا FK محلي حسب TD-21 §5.5 وTD-32G §12.1.
/// كل اختبار ينشئ قاعدة مؤقتة بـ DDL داخلي مستقل ولا يمس عقود الدفع المشتركة.
/// </summary>
public sealed class BranchAndCentralRefundRelationshipFkTests
{
    private const string BranchRefundRelationshipSchema = """
        CREATE TABLE sales.SalesInvoices
        (
            SalesInvoiceId uniqueidentifier NOT NULL CONSTRAINT PK_SalesInvoices PRIMARY KEY
        );

        CREATE TABLE sales.CashDrawerTransactions
        (
            CashDrawerTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_CashDrawerTransactions PRIMARY KEY
        );

        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            SourceTransactionId uniqueidentifier NOT NULL,
            CONSTRAINT FK_PaymentTransactions_SalesInvoices
                FOREIGN KEY (SourceTransactionId)
                REFERENCES sales.SalesInvoices (SalesInvoiceId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            RefundAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_Refunds_RefundAmount_Positive CHECK (RefundAmount > 0)
        );

        CREATE TABLE payments.RefundLines
        (
            RefundLineId uniqueidentifier NOT NULL CONSTRAINT PK_RefundLines PRIMARY KEY,
            RefundId uniqueidentifier NOT NULL,
            RefundedQuantity decimal(18,3) NULL,
            LineRefundAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_RefundLines_RefundedQuantity_Positive_WhenPresent
                CHECK (RefundedQuantity IS NULL OR RefundedQuantity > 0),
            CONSTRAINT CK_RefundLines_LineRefundAmount_Positive
                CHECK (LineRefundAmount > 0),
            CONSTRAINT FK_RefundLines_Refunds
                FOREIGN KEY (RefundId)
                REFERENCES payments.Refunds (RefundId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundTenderAllocations
        (
            RefundTenderAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_RefundTenderAllocations PRIMARY KEY,
            RefundId uniqueidentifier NOT NULL,
            OriginalPaymentTransactionId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_RefundTenderAllocations_Refund_OriginalTransaction
                UNIQUE (RefundId, OriginalPaymentTransactionId),
            CONSTRAINT FK_RefundTenderAllocations_Refunds
                FOREIGN KEY (RefundId)
                REFERENCES payments.Refunds (RefundId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_RefundTenderAllocations_PaymentTransactions
                FOREIGN KEY (OriginalPaymentTransactionId)
                REFERENCES payments.PaymentTransactions (PaymentTransactionId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundExecutions
        (
            RefundExecutionId uniqueidentifier NOT NULL CONSTRAINT PK_RefundExecutions PRIMARY KEY,
            RefundId uniqueidentifier NOT NULL,
            OperationId uniqueidentifier NOT NULL,
            CashDrawerTransactionId uniqueidentifier NOT NULL,
            CONSTRAINT UQ_RefundExecutions_RefundId UNIQUE (RefundId),
            CONSTRAINT UQ_RefundExecutions_OperationId UNIQUE (OperationId),
            CONSTRAINT UQ_RefundExecutions_CashDrawerTransactionId UNIQUE (CashDrawerTransactionId),
            CONSTRAINT FK_RefundExecutions_CashDrawerTransactions
                FOREIGN KEY (CashDrawerTransactionId)
                REFERENCES sales.CashDrawerTransactions (CashDrawerTransactionId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionRequests
        (
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionRequests PRIMARY KEY,
            RefundId uniqueidentifier NOT NULL,
            RequestedByEmployeeId uniqueidentifier NOT NULL
        );
        """;

    private const string CentralRefundRelationshipSchema = """
        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            CONSTRAINT AK_Refunds_SourceBranch_SourceRecord
                UNIQUE (SourceBranchId, SourceRecordId)
        );

        CREATE TABLE payments.RefundLines
        (
            RefundLineId uniqueidentifier NOT NULL CONSTRAINT PK_RefundLines PRIMARY KEY,
            SourceBranchId uniqueidentifier NOT NULL,
            SourceRecordId uniqueidentifier NOT NULL,
            RefundId uniqueidentifier NOT NULL,
            LineRefundAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_RefundLines_LineRefundAmount_Positive
                CHECK (LineRefundAmount > 0),
            CONSTRAINT FK_RefundLines_Refunds
                FOREIGN KEY (SourceBranchId, RefundId)
                REFERENCES payments.Refunds (SourceBranchId, SourceRecordId)
                ON DELETE NO ACTION
        );
        """;

    /// <summary>
    /// علاقات الفروع: مصدر الفاتورة المحلي وإعادة الاسترداد والأطراف النقدية
    /// تقبل الأصول الحقيقية وتُرفض الأصول المجهولة، وتخصيص النقدية الواحد
    /// لا يخصم نفس المعامل مرتين، والحذف محجوب بـ547.
    /// </summary>
    [Fact]
    public async Task Branch_Refund_Relationship_Fks_Accept_Real_Parents_And_Reject_Unknown_Or_Deleted_Ones()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchRefundRelationshipFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(BranchRefundRelationshipSchema);

        await database.ExecuteAsync("""
            INSERT INTO sales.SalesInvoices (SalesInvoiceId)
            VALUES ('d1000000-0000-0000-0000-000000000001');

            INSERT INTO sales.CashDrawerTransactions (CashDrawerTransactionId)
            VALUES ('d1000000-0000-0000-0000-000000000002');

            INSERT INTO payments.PaymentTransactions (PaymentTransactionId, SourceTransactionId)
            VALUES ('d1000000-0000-0000-0000-000000000010', 'd1000000-0000-0000-0000-000000000001');

            INSERT INTO payments.Refunds (RefundId, RefundAmount)
            VALUES ('d1000000-0000-0000-0000-000000000020', 1.000);

            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d1000000-0000-0000-0000-000000000030', 'd1000000-0000-0000-0000-000000000020', 1.000, 1.000);

            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, RefundId, OriginalPaymentTransactionId)
            VALUES ('d1000000-0000-0000-0000-000000000040', 'd1000000-0000-0000-0000-000000000020',
                    'd1000000-0000-0000-0000-000000000010');

            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d1000000-0000-0000-0000-000000000050', 'd1000000-0000-0000-0000-000000000020',
                    'd1000000-0000-0000-0000-000000000060', 'd1000000-0000-0000-0000-000000000002');
            """);

        // معامل بمصدر فاتورة مجهول يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions (PaymentTransactionId, SourceTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f1', 'd1000000-0000-0000-0000-0000000000fe');
            """);

        // سطر استرداد بparent مجهول يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d1000000-0000-0000-0000-0000000000f2', 'd1000000-0000-0000-0000-0000000000fe', 1.000, 1.000);
            """);

        // تخصيص النقدية: استرداد مجهول ومصدر دفع مجهول يُرفضان، والتكرار للاسترداد نفسه يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, RefundId, OriginalPaymentTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f3', 'd1000000-0000-0000-0000-0000000000fe',
                    'd1000000-0000-0000-0000-000000000010');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, RefundId, OriginalPaymentTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f4', 'd1000000-0000-0000-0000-000000000020',
                    'd1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundTenderAllocations
                (RefundTenderAllocationId, RefundId, OriginalPaymentTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f5', 'd1000000-0000-0000-0000-000000000020',
                    'd1000000-0000-0000-0000-000000000010');
            """);

        // تنفيذ النقدية بحدث درج نقد مجهول يُرفض (باسترداد جديد حتى لا يسبق انتهاك تفرد التنفيذ فحص FK).
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f6', 'd1000000-0000-0000-0000-0000000000ff',
                    'd1000000-0000-0000-0000-000000000061', 'd1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d1000000-0000-0000-0000-0000000000f7', 'd1000000-0000-0000-0000-000000000020',
                    'd1000000-0000-0000-0000-000000000062', 'd1000000-0000-0000-0000-000000000002');
            """);

        // NO ACTION: حذف الفاتورة أو الاسترداد أو حدث الدرج محجوب ما دام له أبناء.
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM sales.SalesInvoices WHERE SalesInvoiceId = 'd1000000-0000-0000-0000-000000000001';
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.Refunds WHERE RefundId = 'd1000000-0000-0000-0000-000000000020';
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM sales.CashDrawerTransactions
            WHERE CashDrawerTransactionId = 'd1000000-0000-0000-0000-000000000002';
            """);
    }

    /// <summary>
    /// قيود سطر الاسترداد: الكمية السالبة أو الصفرية والصفرية والمبلغ غير الموجب
    /// يُرفضان بالقيود المسمّاة، والصف بكمية NULL ومبلغ موجب مقبول.
    /// </summary>
    [Fact]
    public async Task Branch_RefundLine_Checks_Reject_NonPositive_Quantity_And_Amount()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchRefundLineChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(BranchRefundRelationshipSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.Refunds (RefundId, RefundAmount)
            VALUES ('d2000000-0000-0000-0000-000000000020', 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d2000000-0000-0000-0000-0000000000f1', 'd2000000-0000-0000-0000-000000000020', 0, 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d2000000-0000-0000-0000-0000000000f2', 'd2000000-0000-0000-0000-000000000020', -1.000, 1.000);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d2000000-0000-0000-0000-0000000000f3', 'd2000000-0000-0000-0000-000000000020', 1.000, 0);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d2000000-0000-0000-0000-0000000000f4', 'd2000000-0000-0000-0000-000000000020', 1.000, -1.000);
            """);

        // الكمية NULL مقبولة للسطر غير المُقاس بالوحدة، والمبلغ الموجب إلزامي.
        await database.ExecuteAsync("""
            INSERT INTO payments.RefundLines
                (RefundLineId, RefundId, RefundedQuantity, LineRefundAmount)
            VALUES ('d2000000-0000-0000-0000-000000000030', 'd2000000-0000-0000-0000-000000000020', NULL, 1.000);
            """);
    }

    /// <summary>
    /// RefundId في تنفيذ النقدية وطلب استثناء الطريقة هوية ارتباط بلا FK محلي:
    /// صف يحمل استردادًا غير موجود يُقبل، وكتالوج sys.foreign_keys يُظهر
    /// CashDrawerTransactionId فقط على التنفيذ وصفر FK على الطلب،
    /// مع بقاء قيود التفرد الثلاثة للتنفيذ مفروضة.
    /// </summary>
    [Fact]
    public async Task Branch_RefundExecution_And_Request_RefundIds_Are_Correlations_Without_Local_Fk()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchRefundIdCorrelation");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("CREATE SCHEMA sales;");
        await database.ExecuteAsync(BranchRefundRelationshipSchema);

        // تنفيذ لاسترداد غير موجود محليًا (استرداد Online معتمد من المركز) يُقبل.
        await database.ExecuteAsync("""
            INSERT INTO sales.CashDrawerTransactions (CashDrawerTransactionId)
            VALUES ('d3000000-0000-0000-0000-000000000002');

            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d3000000-0000-0000-0000-000000000050', 'd3000000-0000-0000-0000-0000000000fe',
                    'd3000000-0000-0000-0000-000000000060', 'd3000000-0000-0000-0000-000000000002');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RefundId, RequestedByEmployeeId)
            VALUES ('d3000000-0000-0000-0000-000000000070', 'd3000000-0000-0000-0000-0000000000fe',
                    'd3000000-0000-0000-0000-000000000080');
            """);

        var executionKeys = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName
            FROM sys.foreign_keys fk
            JOIN sys.tables t ON t.object_id = fk.parent_object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = 'payments' AND t.name = 'RefundExecutions';
            """);

        var executionForeignKeyNames = executionKeys
            .Select(row => (string)row["ForeignKeyName"]!)
            .ToArray();

        // القيد المحلي الوحيد على التنفيذ هو درج النقدية؛ RefundId ليس FK.
        Assert.Equal(new[] { "FK_RefundExecutions_CashDrawerTransactions" }, executionForeignKeyNames);

        var requestKeys = await database.QueryAsync("""
            SELECT fk.name AS ForeignKeyName
            FROM sys.foreign_keys fk
            JOIN sys.tables t ON t.object_id = fk.parent_object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = 'payments' AND t.name = 'RefundMethodExceptionRequests';
            """);

        // الطلب لا يملك أي FK: RefundId هوية ارتباط مع المركز.
        Assert.Empty(requestKeys);

        // قيود التفرد الثلاثة للتنفيذ تبقى مفروضة رغم غياب FK الاسترداد.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d3000000-0000-0000-0000-0000000000f1', 'd3000000-0000-0000-0000-0000000000fe',
                    'd3000000-0000-0000-0000-000000000061', 'd3000000-0000-0000-0000-000000000003');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d3000000-0000-0000-0000-0000000000f2', 'd3000000-0000-0000-0000-0000000000ff',
                    'd3000000-0000-0000-0000-000000000060', 'd3000000-0000-0000-0000-000000000003');
            """);

        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, RefundId, OperationId, CashDrawerTransactionId)
            VALUES ('d3000000-0000-0000-0000-0000000000f3', 'd3000000-0000-0000-0000-0000000000ff',
                    'd3000000-0000-0000-0000-000000000062', 'd3000000-0000-0000-0000-000000000002');
            """);
    }

    /// <summary>
    /// هوية المصدر المركزية: مفتاح (SourceBranchId, SourceRecordId) فريد،
    /// وسطر الاسترداد يجد أصله عبر المفتاح المركّب فقط فلا يقبل فرعًا مغايرًا
    /// ولا استردادًا مجهولًا، مع بقاء قيد المبلغ الموجب مفروضًا.
    /// </summary>
    [Fact]
    public async Task Central_Refund_Source_Identity_Ak_And_RefundLines_Composite_Fk_Are_Enforced()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundSourceIdentity");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(CentralRefundRelationshipSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.Refunds (RefundId, SourceBranchId, SourceRecordId)
            VALUES ('d4000000-0000-0000-0000-000000000001', 'd4000000-0000-0000-0000-0000000000f0',
                    'd4000000-0000-0000-0000-000000000001');

            INSERT INTO payments.RefundLines
                (RefundLineId, SourceBranchId, SourceRecordId, RefundId, LineRefundAmount)
            VALUES ('d4000000-0000-0000-0000-000000000010', 'd4000000-0000-0000-0000-0000000000f0',
                    'd4000000-0000-0000-0000-000000000010', 'd4000000-0000-0000-0000-000000000001', 1.000);
            """);

        // تكرار هوية المصدر (فرع + سجل) يُرفض.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.Refunds (RefundId, SourceBranchId, SourceRecordId)
            VALUES ('d4000000-0000-0000-0000-000000000002', 'd4000000-0000-0000-0000-0000000000f0',
                    'd4000000-0000-0000-0000-000000000001');
            """);

        // سطر بنفس رقم الاسترداد لكن بفرع مغاير لا يجد أصله عبر المفتاح المركّب.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, SourceBranchId, SourceRecordId, RefundId, LineRefundAmount)
            VALUES ('d4000000-0000-0000-0000-0000000000f1', 'd4000000-0000-0000-0000-0000000000f1',
                    'd4000000-0000-0000-0000-0000000000f1', 'd4000000-0000-0000-0000-000000000001', 1.000);
            """);

        // سطر باسترداد مجهول يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, SourceBranchId, SourceRecordId, RefundId, LineRefundAmount)
            VALUES ('d4000000-0000-0000-0000-0000000000f2', 'd4000000-0000-0000-0000-0000000000f0',
                    'd4000000-0000-0000-0000-0000000000f2', 'd4000000-0000-0000-0000-0000000000fe', 1.000);
            """);

        // قيد المبلغ الموجب على السطر المركزي مفروض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.RefundLines
                (RefundLineId, SourceBranchId, SourceRecordId, RefundId, LineRefundAmount)
            VALUES ('d4000000-0000-0000-0000-0000000000f3', 'd4000000-0000-0000-0000-0000000000f0',
                    'd4000000-0000-0000-0000-0000000000f3', 'd4000000-0000-0000-0000-000000000001', 0);
            """);

        // NO ACTION: حذف أصل الاسترداد محجوب ما دام له سطر.
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.Refunds WHERE RefundId = 'd4000000-0000-0000-0000-000000000001';
            """);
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
