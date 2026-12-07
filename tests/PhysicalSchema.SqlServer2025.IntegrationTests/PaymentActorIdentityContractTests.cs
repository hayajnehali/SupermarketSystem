using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لهوية الممثلين وعقود المفاتيح الخارجية لـ Payments &amp; Refunds (F-47-05)
/// وفق TD-32H §17.5 و TD-32G §18.2 و TD-32A §14.4.
/// هذه عقود DDL معزولة تتحقق من سلوك SQL الفعلي؛ لا تمثل نشر مخطط إنتاجي أو EF Core أو migrations.
/// </summary>
public sealed class PaymentActorIdentityContractTests
{
    private static readonly Guid CentralUser = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondCentralUser = Guid.Parse("a1000000-0000-0000-0000-000000000002");
    private static readonly Guid UnknownUser = Guid.Parse("a1000000-0000-0000-0000-000000000099");
    private static readonly Guid CentralEmployee = Guid.Parse("b1000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondCentralEmployee = Guid.Parse("b1000000-0000-0000-0000-000000000002");
    private static readonly Guid UnknownEmployee = Guid.Parse("b1000000-0000-0000-0000-000000000099");

    [Fact]
    public async Task Central_Actor_Fk_Catalog_Matches_The_Approved_Actor_Matrix()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentActorFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);

        // TD-32H §17.5: أربعة ممثلين بشريين إلى auth.Users وثلاثة ممثلين موظف إلى org.Employees،
        // جميعها محليّة و NO ACTION، مع صفرية/nullability المعتمدة بالضبط.
        var rows = await database.QueryAsync("""
            SELECT  parentTable.name AS TableName,
                    parentColumn.name AS ColumnName,
                    parentColumn.is_nullable AS IsNullable,
                    referencedTable.name AS ReferencedTable,
                    referencedColumn.name AS ReferencedColumn,
                    foreignKey.delete_referential_action AS DeleteAction,
                    foreignKey.is_disabled AS IsDisabled,
                    foreignKey.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys AS foreignKey
            INNER JOIN sys.foreign_key_columns AS keyColumn
                ON keyColumn.constraint_object_id = foreignKey.object_id
            INNER JOIN sys.tables AS parentTable ON parentTable.object_id = foreignKey.parent_object_id
            INNER JOIN sys.columns AS parentColumn
                ON parentColumn.object_id = parentTable.object_id
               AND parentColumn.column_id = keyColumn.parent_column_id
            INNER JOIN sys.tables AS referencedTable ON referencedTable.object_id = foreignKey.referenced_object_id
            INNER JOIN sys.columns AS referencedColumn
                ON referencedColumn.object_id = referencedTable.object_id
               AND referencedColumn.column_id = keyColumn.referenced_column_id
            WHERE SCHEMA_NAME(parentTable.schema_id) = 'payments'
              AND parentColumn.name IN
                  ('CreatedByUserId', 'ReviewedByUserId', 'DecidedByUserId', 'RequestedByUserId',
                   'ConfirmedByEmployeeId', 'RequestedByEmployeeId')
            ORDER BY parentTable.name, parentColumn.name;
            """);

        var actual = rows
            .Select(row => (
                Table: (string)row["TableName"]!,
                Column: (string)row["ColumnName"]!,
                Nullable: Convert.ToBoolean(row["IsNullable"]),
                Principal: (string)row["ReferencedTable"]!,
                PrincipalColumn: (string)row["ReferencedColumn"]!,
                DeleteAction: Convert.ToByte(row["DeleteAction"]),
                Disabled: Convert.ToBoolean(row["IsDisabled"]),
                NotTrusted: Convert.ToBoolean(row["IsNotTrusted"])))
            .OrderBy(entry => entry.Table, StringComparer.Ordinal)
            .ThenBy(entry => entry.Column, StringComparer.Ordinal)
            .ToArray();

        var expected = new[]
        {
            ("PaymentProviders", "CreatedByUserId", false, "Users", "UserId"),
            ("PaymentReconciliations", "ReviewedByUserId", true, "Users", "UserId"),
            ("Refunds", "RequestedByEmployeeId", true, "Employees", "EmployeeId"),
            ("Refunds", "RequestedByUserId", true, "Users", "UserId"),
            ("RefundMethodExceptionDecisions", "DecidedByUserId", false, "Users", "UserId"),
            ("RefundMethodExceptionRequests", "RequestedByEmployeeId", false, "Employees", "EmployeeId"),
            ("PaymentTransactions", "ConfirmedByEmployeeId", true, "Employees", "EmployeeId"),
        }
        .OrderBy(entry => entry.Item1, StringComparer.Ordinal)
        .ThenBy(entry => entry.Item2, StringComparer.Ordinal)
        .Select(entry => (entry.Item1, entry.Item2, entry.Item3, entry.Item4, entry.Item5))
        .ToArray();

        Assert.Equal(expected, actual.Select(entry =>
            (entry.Table, entry.Column, entry.Nullable, entry.Principal, entry.PrincipalColumn)).ToArray());

        Assert.All(actual, entry =>
        {
            Assert.Equal(0, entry.DeleteAction);
            Assert.False(entry.Disabled, $"{entry.Table}.{entry.Column} FK must be enabled.");
            Assert.False(entry.NotTrusted, $"{entry.Table}.{entry.Column} FK must be trusted.");
        });

        // لا توجد أي مفتاح خارجي إضافي على أعمدة الممثلين: لا علاقة متعددة الأنواع ولا هدف غير معتمد.
        Assert.Equal(7, actual.Length);
    }

    [Fact]
    public async Task Central_User_Actor_Fks_Accept_Real_Users_And_Reject_Unknown_Or_Deleted_Users()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentUserActors");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedPrincipalsAsync(database);

        // الممثلون الأربعة المعتمدون إلى auth.Users يقبلون مستخدمًا حقيقيًا موجودًا محليًا.
        await database.ExecuteAsync($"""
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderStatus, CreatedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000001', 1, '{CentralUser}');

            INSERT INTO payments.PaymentReconciliations (PaymentReconciliationId, ReconciliationStatus, ReviewedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000002', 1, '{CentralUser}');

            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000003', 2, NULL, '{CentralUser}');

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000004', 4, 1, 10.500, NULL, '{CentralUser}');
            """);

        // مراجع مستخدم غير موجود تُرفض من كل عقد ممثل محلي.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderStatus, CreatedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000011', 1, '{UnknownUser}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.PaymentReconciliations (PaymentReconciliationId, ReconciliationStatus, ReviewedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000012', 1, '{UnknownUser}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000013', 2, NULL, '{UnknownUser}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000014', 4, 1, 1.000, NULL, '{UnknownUser}');
            """);

        // صفرية الأعمدة: الممثلون الإلزاميون يرفضون NULL، والمراجع الاختياري يقبله.
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderStatus, CreatedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000021', 1, NULL);
            """);
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000022', 2, NULL, NULL);
            """);
        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentReconciliations (PaymentReconciliationId, ReconciliationStatus, ReviewedByUserId)
            VALUES ('c1000000-0000-0000-0000-000000000023', 2, NULL);
            """);

        // NO ACTION: سجل ممثل مرجعي لا يُحذف ما دامت سجلات الدفع موجودة.
        await AssertConstraintViolationAsync(database, $"""
            DELETE FROM auth.Users WHERE UserId = '{CentralUser}';
            """);
    }

    [Fact]
    public async Task Central_Employee_Actor_Fks_Accept_Employees_And_Reject_Unknown_Or_Deleted_Employees()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentEmployeeActors");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedPrincipalsAsync(database);

        // نسخ POS المزامنة في Central تستخدم org.Employees محليًا، مع بقاء العمود اختياريًا في الإثبات التاريخي.
        await database.ExecuteAsync($"""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount, ConfirmedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000001', 1, 1, 3, 12.750, '{CentralEmployee}');

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('d1000000-0000-0000-0000-000000000002', 1, 1, 5.000, '{CentralEmployee}', NULL);

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000003', 1, '{CentralEmployee}');

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount, ConfirmedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000004', 2, 2, 3, 9.000, NULL);
            """);

        // موظف غير موجود يُرفض من عقود Central الموظف الثلاثة.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount, ConfirmedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000011', 1, 1, 3, 1.000, '{UnknownEmployee}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('d1000000-0000-0000-0000-000000000012', 3, 1, 1.000, '{UnknownEmployee}', NULL);
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000013', 1, '{UnknownEmployee}');
            """);

        // صفرية: نسخة الطلب المركزية تجعل هوية الموظف إلزامية.
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES ('d1000000-0000-0000-0000-000000000021', 1, NULL);
            """);

        // NO ACTION: موظف مرجعي لا يُحذف ما دامت سجلات الدفع موجودة.
        await AssertConstraintViolationAsync(database, $"""
            DELETE FROM org.Employees WHERE EmployeeId = '{CentralEmployee}';
            """);
    }

    [Fact]
    public async Task Central_Refunds_Actor_Representation_Allows_Exactly_One_Channel_Specific_Actor()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundActorRepresentation");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedPrincipalsAsync(database);

        // الحالتان المعتمدتان: POSReturn/PaidInvoiceCancellation يطلب موظف، و OnlineOrderCancellation يطلب مستخدمًا.
        await database.ExecuteAsync($"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000001', 1, 1, 10.000, '{CentralEmployee}', NULL),
                   ('e1000000-0000-0000-0000-000000000002', 3, 2, 20.000, '{SecondCentralEmployee}', NULL),
                   ('e1000000-0000-0000-0000-000000000003', 4, 3, 30.000, NULL, '{CentralUser}');
            """);

        // ممثلان متعايران معًا مرفوضان.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000011', 1, 1, 1.000, '{CentralEmployee}', '{CentralUser}');
            """);

        // غياب الممثل المطلوب للقناة مرفوض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000012', 1, 1, 1.000, NULL, NULL);
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000013', 4, 1, 1.000, '{CentralEmployee}', NULL);
            """);

        // ممثل من فضاء خاطئ لنوع المصدر مرفوض: لا يمكن لموظف Branch أن يمثل طلبًا مركزيًا ولا العكس.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000014', 1, 1, 1.000, NULL, '{CentralUser}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000015', 4, 1, 1.000, '{CentralEmployee}', '{CentralUser}');
            """);

        // OnlineOrderReturn=2 محجوز ومرفوض من قيد المصدر، أي أنه لا يمثل ممثلًا معتمدًا.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e1000000-0000-0000-0000-000000000016', 2, 1, 1.000, '{CentralEmployee}', NULL);
            """);
    }

    [Fact]
    public async Task Branch_Actor_Fields_Are_Correlation_Identity_Without_Local_Employee_Fk()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentActorCorrelation");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Branch);

        // لا توجد أي مفاتيح خارجية على أعمدة الممثلين في Branch، ولا جدول موظفين محلي المرجع إليه.
        var foreignKeys = await database.QueryAsync("""
            SELECT  parentTable.name AS TableName,
                    parentColumn.name AS ColumnName,
                    referencedTable.name AS ReferencedTable
            FROM sys.foreign_keys AS foreignKey
            INNER JOIN sys.foreign_key_columns AS keyColumn
                ON keyColumn.constraint_object_id = foreignKey.object_id
            INNER JOIN sys.tables AS parentTable ON parentTable.object_id = foreignKey.parent_object_id
            INNER JOIN sys.columns AS parentColumn
                ON parentColumn.object_id = parentTable.object_id
               AND parentColumn.column_id = keyColumn.parent_column_id
            INNER JOIN sys.tables AS referencedTable ON referencedTable.object_id = foreignKey.referenced_object_id
            WHERE SCHEMA_NAME(parentTable.schema_id) = 'payments';
            """);
        Assert.Empty(foreignKeys);

        var actorColumns = await database.QueryAsync("""
            SELECT TABLE_NAME AS TableName, COLUMN_NAME AS ColumnName, IS_NULLABLE AS IsNullable
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'payments'
              AND COLUMN_NAME IN ('ConfirmedByEmployeeId', 'RequestedByEmployeeId', 'ExecutedByEmployeeId');
            """);
        Assert.Equal(4, actorColumns.Count);

        var notNullActorColumns = actorColumns
            .Where(column => string.Equals((string?)column["IsNullable"], "NO", StringComparison.OrdinalIgnoreCase))
            .Select(column => $"{column["TableName"]}.{column["ColumnName"]}")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            new[]
            {
                "RefundExecutions.ExecutedByEmployeeId",
                "RefundMethodExceptionRequests.RequestedByEmployeeId",
                "Refunds.RequestedByEmployeeId",
            },
            notNullActorColumns);

        // هوية الموظف ارتباطية: معرّف عشوائي بدون أي أصل في قاعدة Branch يُقبل، لأنه يُتحقق منه عبر الجلسة واللقطة.
        await database.ExecuteAsync($"""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount, ConfirmedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000001', 1, 1, 3, 4.500, '{UnknownEmployee}');

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000002', 1, 1, 4.500, '{UnknownEmployee}');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000003', 1, '{UnknownEmployee}');

            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000004', 1, 4.500, NULL, '{UnknownEmployee}');
            """);

        // صفرية الأعمدة الإلزامية في Branch، مع بقاء ConfirmedByEmployeeId اختياريًا على مستوى العمود
        // (إلزامه إلزامي في تدفق تأكيد POS عبر التطبيق، TD-21 §4.1).
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000011', 1, 1, 1.000, NULL);
            """);
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000012', 1, NULL);
            """);
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('f1000000-0000-0000-0000-000000000013', 1, 1.000, NULL, NULL);
            """);

        // Branch لا تخزّن RequestedByUserId على الإطلاق (TD-32H §17.5)؛ لا يوجد أي عمود لفضاء المستخدم.
        var userActorColumns = await database.QueryAsync("""
            SELECT COLUMN_NAME AS ColumnName
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'payments' AND COLUMN_NAME = 'RequestedByUserId';
            """);
        Assert.Empty(userActorColumns);
    }

    [Fact]
    public async Task System_Service_Actors_Have_No_Payments_Column_And_Use_The_Approved_ActorKind_Reference_Design()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("PaymentActorKindReference");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);

        // TD-32H §17.5: لا يقبل أي حقل ممثل مالي في Payments تمثيل System/Service، ولا يوجد عمود ActorKind/ActorReference.
        var actorKindColumns = await database.QueryAsync("""
            SELECT TABLE_NAME AS TableName, COLUMN_NAME AS ColumnName
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'payments'
              AND (COLUMN_NAME LIKE '%ActorKind%' OR COLUMN_NAME LIKE '%ActorReference%');
            """);
        Assert.Empty(actorKindColumns);

        // النمط المعتمد الوحيد لتمثيل System/Service هو تصميم ActorKind/Reference في TD-32A §14.4؛
        // يُختبر هنا كعقد مطابقة دون تعديل أي قرار معتمد، ودون نقله إلى Payments.
        // ملاحظة سلوكية موثّقة: قيد CHECK في SQL Server يرفض فقط عندما تكون النتيجة FALSE؛
        // نتيجة UNKNOWN (مثل LEN(NULL) أو NULL = 2) تُقبل، لذا يجب تضمين IS NOT NULL
        // صراحةً لترجمة "non-null and non-empty" في TD-32A §14.4 حالات 3 و4 إلى T-SQL
        // بشكل صحيح، حتى لا تُقبل صفوف جزئية مثل (Kind NULL + Reference غير NULL).
        await database.ExecuteAsync("""
            CREATE TABLE org.RegisteredDevices
            (
                RegisteredDeviceId uniqueidentifier NOT NULL CONSTRAINT PK_RegisteredDevices PRIMARY KEY,
                RevokedByUserId uniqueidentifier NULL,
                RevokedByActorKind tinyint NULL,
                RevokedByActorReference nvarchar(128) NULL,
                CONSTRAINT FK_RegisteredDevices_Users_RevokedByUserId
                    FOREIGN KEY (RevokedByUserId) REFERENCES auth.Users (UserId) ON DELETE NO ACTION,
                CONSTRAINT CK_RegisteredDevices_RevokedByActor_Representation CHECK
                (
                    (RevokedByUserId IS NULL AND RevokedByActorKind IS NULL AND RevokedByActorReference IS NULL)
                    OR (RevokedByUserId IS NOT NULL AND RevokedByActorKind IS NOT NULL
                        AND RevokedByActorKind = 1 AND RevokedByActorReference IS NULL)
                    OR (RevokedByUserId IS NULL AND RevokedByActorKind IS NOT NULL
                        AND RevokedByActorKind = 2
                        AND RevokedByActorReference IS NOT NULL
                        AND LEN(LTRIM(RTRIM(RevokedByActorReference))) > 0)
                    OR (RevokedByUserId IS NULL AND RevokedByActorKind IS NOT NULL
                        AND RevokedByActorKind = 3
                        AND RevokedByActorReference IS NOT NULL
                        AND LEN(LTRIM(RTRIM(RevokedByActorReference))) > 0)
                )
            );

            INSERT INTO auth.Users (UserId) VALUES ('a1000000-0000-0000-0000-000000000001');
            """);

        // الحالات الأربع المعتمدة: لا ممثل، مستخدم، نظام، خدمة.
        await database.ExecuteAsync("""
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES
                ('a2000000-0000-0000-0000-000000000001', NULL, NULL, NULL),
                ('a2000000-0000-0000-0000-000000000002', 'a1000000-0000-0000-0000-000000000001', 1, NULL),
                ('a2000000-0000-0000-0000-000000000003', NULL, 2, N'device-revocation-worker'),
                ('a2000000-0000-0000-0000-000000000004', NULL, 3, N'access-admin-service');
            """);

        // قيم غير معتمدة أو تركيبات جزئية أو مستخدم مفبروك مرفوضة.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000011', NULL, 4, N'unknown-kind');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000012', NULL, 2, NULL);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000013', NULL, 3, N'   ');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000014',
                    'a1000000-0000-0000-0000-000000000001', 2, N'impersonated-system');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000015', 'a1000000-0000-0000-0000-000000000001', 1, N'extra-reference');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000016', NULL, NULL, N'missing-kind');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO org.RegisteredDevices
                (RegisteredDeviceId, RevokedByUserId, RevokedByActorKind, RevokedByActorReference)
            VALUES ('a2000000-0000-0000-0000-000000000017', 'a1000000-0000-0000-0000-000000000099', 1, NULL);
            """);
    }

    private static async Task SeedPrincipalsAsync(SqlServer2025TestDatabase database)
    {
        await database.ExecuteAsync($"""
            INSERT INTO auth.Users (UserId) VALUES ('{CentralUser}'), ('{SecondCentralUser}');
            INSERT INTO org.Employees (EmployeeId) VALUES ('{CentralEmployee}'), ('{SecondCentralEmployee}');
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
            VALUES ('b2000000-0000-0000-0000-000000000001', 1, 1);
            """);
    }

    /// <summary>
    /// CHECK أو FOREIGN KEY أو PRIMARY KEY/UNIQUE: SQL Server يعيد الخطأ 547 في كل حالات القيد المخالفة.
    /// </summary>
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    /// <summary>
    /// انتهاك قيد NOT NULL: SQL Server يعيد الخطأ 515.
    /// </summary>
    private static async Task AssertNotNullViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(515, exception.Number);
    }
}
