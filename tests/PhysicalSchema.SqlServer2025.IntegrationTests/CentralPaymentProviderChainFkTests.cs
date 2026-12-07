using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات عقد SQL Server 2025 لسلسلة مزوّدي الدفع في Central: مفاتيح FK المعلنة في
/// TD-32H §16.1 وقيود التفرد والنطاق المُرشّحة في TD-32H §11 وTD-21 §3.2/§4.1/§4.2/§4.3.
/// كل اختبار ينشئ قاعدة مؤقتة بـ DDL داخلي مستقل ولا يمس عقود الدفع المشتركة،
/// ولا يمثل دليلًا تشغيليًا ولا يغيّر أي قرار معتمد.
/// </summary>
public sealed class CentralPaymentProviderChainFkTests
{
    private const string CentralProviderChainSchema = """
        CREATE TABLE payments.PaymentProviders
        (
            PaymentProviderId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviders PRIMARY KEY,
            ProviderCode nvarchar(80) NOT NULL,
            CONSTRAINT AK_PaymentProviders_ProviderCode UNIQUE (ProviderCode)
        );

        CREATE TABLE payments.PaymentProviderAccounts
        (
            PaymentProviderAccountId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderAccounts PRIMARY KEY,
            PaymentProviderId uniqueidentifier NOT NULL,
            AccountCode nvarchar(80) NOT NULL,
            Environment tinyint NOT NULL,
            MerchantAccountReference nvarchar(150) NULL,
            CONSTRAINT AK_PaymentProviderAccounts_Environment
                UNIQUE (PaymentProviderAccountId, Environment),
            CONSTRAINT UQ_PaymentProviderAccounts_PaymentProvider_AccountCode
                UNIQUE (PaymentProviderId, AccountCode),
            CONSTRAINT FK_PaymentProviderAccounts_PaymentProviders
                FOREIGN KEY (PaymentProviderId)
                REFERENCES payments.PaymentProviders (PaymentProviderId)
                ON DELETE NO ACTION
        );

        CREATE UNIQUE INDEX UX_PaymentProviderAccounts_PaymentProvider_MerchantAccountReference
            ON payments.PaymentProviderAccounts (PaymentProviderId, Environment, MerchantAccountReference)
            WHERE MerchantAccountReference IS NOT NULL;

        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY,
            PaymentProviderAccountId uniqueidentifier NULL,
            CONSTRAINT FK_PaymentMethods_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            PaymentMethodId uniqueidentifier NOT NULL,
            PaymentProviderAccountId uniqueidentifier NULL,
            IdempotencyKey uniqueidentifier NOT NULL,
            ExternalReference nvarchar(150) NULL,
            CONSTRAINT UQ_PaymentTransactions_IdempotencyKey UNIQUE (IdempotencyKey),
            CONSTRAINT FK_PaymentTransactions_PaymentMethods
                FOREIGN KEY (PaymentMethodId)
                REFERENCES payments.PaymentMethods (PaymentMethodId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_PaymentTransactions_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId)
                ON DELETE NO ACTION
        );

        CREATE UNIQUE INDEX UX_PaymentTransactions_Account_IdempotencyKey
            ON payments.PaymentTransactions (PaymentProviderAccountId, IdempotencyKey)
            WHERE PaymentProviderAccountId IS NOT NULL;

        CREATE UNIQUE INDEX UX_PaymentTransactions_Account_ExternalReference
            ON payments.PaymentTransactions (PaymentProviderAccountId, ExternalReference)
            WHERE PaymentProviderAccountId IS NOT NULL AND ExternalReference IS NOT NULL;

        CREATE TABLE payments.PaymentProviderConfigurations
        (
            PaymentProviderConfigurationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderConfigurations PRIMARY KEY,
            PaymentProviderAccountId uniqueidentifier NOT NULL,
            Environment tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            CONSTRAINT UQ_PaymentProviderConfigurations_Account_EffectiveFrom
                UNIQUE (PaymentProviderAccountId, EffectiveFromUtc),
            CONSTRAINT FK_PaymentProviderConfigurations_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId, Environment)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId, Environment)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentProviderEvents
        (
            PaymentProviderEventId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderEvents PRIMARY KEY,
            PaymentProviderAccountId uniqueidentifier NOT NULL,
            ProviderEventId nvarchar(180) NOT NULL,
            CONSTRAINT UQ_PaymentProviderEvents_Account_ProviderEvent
                UNIQUE (PaymentProviderAccountId, ProviderEventId),
            CONSTRAINT FK_PaymentProviderEvents_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentAttempts
        (
            PaymentAttemptId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentAttempts PRIMARY KEY,
            PaymentTransactionId uniqueidentifier NOT NULL,
            PaymentProviderAccountId uniqueidentifier NULL,
            AttemptNumber int NOT NULL,
            CONSTRAINT UQ_PaymentAttempts_Transaction_AttemptNumber
                UNIQUE (PaymentTransactionId, AttemptNumber),
            CONSTRAINT FK_PaymentAttempts_PaymentTransactions
                FOREIGN KEY (PaymentTransactionId)
                REFERENCES payments.PaymentTransactions (PaymentTransactionId)
                ON DELETE NO ACTION,
            CONSTRAINT FK_PaymentAttempts_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId)
                ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentReconciliations
        (
            PaymentReconciliationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliations PRIMARY KEY,
            PaymentProviderAccountId uniqueidentifier NOT NULL,
            SettlementReference nvarchar(150) NOT NULL,
            CONSTRAINT UQ_PaymentReconciliations_Account_SettlementReference
                UNIQUE (PaymentProviderAccountId, SettlementReference),
            CONSTRAINT FK_PaymentReconciliations_PaymentProviderAccounts
                FOREIGN KEY (PaymentProviderAccountId)
                REFERENCES payments.PaymentProviderAccounts (PaymentProviderAccountId)
                ON DELETE NO ACTION
        );
        """;

    /// <summary>
    /// سلسلة المزوّد الحقيقية تُقبل في كل جدول، وأصل مجهول يُرفض بـ547 في كل FK،
    /// وحذف أصل له أبناء محذوفًا محجوبًا بـ547 (NO ACTION) دون أي سلوك cascade.
    /// </summary>
    [Fact]
    public async Task Central_Provider_Chain_Fks_Accept_Real_Parents_And_Reject_Unknown_Or_Deleted_Parents()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralProviderChainFks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(CentralProviderChainSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderCode)
            VALUES ('b1000000-0000-0000-0000-000000000001', 'PROVIDER-A');

            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment, MerchantAccountReference)
            VALUES
                ('b1000000-0000-0000-0000-000000000010', 'b1000000-0000-0000-0000-000000000001', 'ACC-A-PROD', 2, 'MERCH-A');

            INSERT INTO payments.PaymentMethods (PaymentMethodId, PaymentProviderAccountId)
            VALUES ('b1000000-0000-0000-0000-000000000020', 'b1000000-0000-0000-0000-000000000010');

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey, ExternalReference)
            VALUES
                ('b1000000-0000-0000-0000-000000000030', 'b1000000-0000-0000-0000-000000000020',
                 'b1000000-0000-0000-0000-000000000010', 'b1000000-0000-0000-0000-0000000000f1', 'EXT-1');

            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PaymentProviderAccountId, Environment, EffectiveFromUtc)
            VALUES
                ('b1000000-0000-0000-0000-000000000040', 'b1000000-0000-0000-0000-000000000010', 2, '2026-01-01T00:00:00');

            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PaymentProviderAccountId, ProviderEventId)
            VALUES
                ('b1000000-0000-0000-0000-000000000050', 'b1000000-0000-0000-0000-000000000010', 'EVT-1');

            INSERT INTO payments.PaymentAttempts
                (PaymentAttemptId, PaymentTransactionId, PaymentProviderAccountId, AttemptNumber)
            VALUES
                ('b1000000-0000-0000-0000-000000000060', 'b1000000-0000-0000-0000-000000000030',
                 'b1000000-0000-0000-0000-000000000010', 1);

            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, PaymentProviderAccountId, SettlementReference)
            VALUES
                ('b1000000-0000-0000-0000-000000000070', 'b1000000-0000-0000-0000-000000000010', 'SETTLE-1');
            """);

        // أصل مجهول في كل موضع FK: يُعزل كل قيد على حدة مع قيم تفرد مغايرة حتى لا يسبق انتهاك التفرد انتهاك FK.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment)
            VALUES ('b1000000-0000-0000-0000-0000000000f1', 'b1000000-0000-0000-0000-0000000000fe', 'ACC-ORPHAN', 1);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentMethods (PaymentMethodId, PaymentProviderAccountId)
            VALUES ('b1000000-0000-0000-0000-0000000000f2', 'b1000000-0000-0000-0000-0000000000fe');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey)
            VALUES ('b1000000-0000-0000-0000-0000000000f3', 'b1000000-0000-0000-0000-0000000000fe',
                    NULL, 'b1000000-0000-0000-0000-0000000000f3');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey)
            VALUES ('b1000000-0000-0000-0000-0000000000f4', 'b1000000-0000-0000-0000-000000000020',
                    'b1000000-0000-0000-0000-0000000000fe', 'b1000000-0000-0000-0000-0000000000f4');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PaymentProviderAccountId, Environment, EffectiveFromUtc)
            VALUES ('b1000000-0000-0000-0000-0000000000f5', 'b1000000-0000-0000-0000-0000000000fe', 1, '2026-02-01T00:00:00');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PaymentProviderAccountId, ProviderEventId)
            VALUES ('b1000000-0000-0000-0000-0000000000f6', 'b1000000-0000-0000-0000-0000000000fe', 'EVT-ORPHAN');
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts
                (PaymentAttemptId, PaymentTransactionId, PaymentProviderAccountId, AttemptNumber)
            VALUES ('b1000000-0000-0000-0000-0000000000f7', 'b1000000-0000-0000-0000-0000000000fe', NULL, 1);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts
                (PaymentAttemptId, PaymentTransactionId, PaymentProviderAccountId, AttemptNumber)
            VALUES ('b1000000-0000-0000-0000-0000000000f8', 'b1000000-0000-0000-0000-000000000030',
                    'b1000000-0000-0000-0000-0000000000fe', 2);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, PaymentProviderAccountId, SettlementReference)
            VALUES ('b1000000-0000-0000-0000-0000000000f9', 'b1000000-0000-0000-0000-0000000000fe', 'SETTLE-ORPHAN');
            """);

        // المفتاح المركب (PaymentProviderAccountId, Environment) هدف FK إلزامي: حساب صحيح ببيئة مخالفة يُرفض.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PaymentProviderAccountId, Environment, EffectiveFromUtc)
            VALUES ('b1000000-0000-0000-0000-0000000000fa', 'b1000000-0000-0000-0000-000000000010', 1, '2026-03-01T00:00:00');
            """);

        // NO ACTION: حذف المزوّد أو الحساب له أبناء محذوفًا محجوب بـ547.
        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentProviders WHERE PaymentProviderId = 'b1000000-0000-0000-0000-000000000001';
            """);

        await AssertDeleteBlockedAsync(database, """
            DELETE FROM payments.PaymentProviderAccounts
            WHERE PaymentProviderAccountId = 'b1000000-0000-0000-0000-000000000010';
            """);
    }

    /// <summary>
    /// نطاقات التفرد في TD-32H §11 وTD-21 §4.1-§4.3: مفتاح الحساب/البيئة المركّب،
    /// (PaymentProviderId, AccountCode)، الفهرس المُرشّح للمعرّف التاجر، وفهارس
    /// المزوّد المُرشّحة على المعاملات، وكلها تُعلن 2601/2627 مع بقاء الصفوف غير المرشّحة مقبولة.
    /// </summary>
    [Fact]
    public async Task Central_Provider_Account_And_Reference_Uniques_Are_Enforced_At_The_Documented_Scope()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralProviderAccountUniques");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync(CentralProviderChainSchema);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderCode)
            VALUES ('b2000000-0000-0000-0000-000000000001', 'PROVIDER-A');

            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment, MerchantAccountReference)
            VALUES
                ('b2000000-0000-0000-0000-000000000010', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-PROD', 2, 'MERCH-A'),
                ('b2000000-0000-0000-0000-000000000011', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-SANDBOX', 1, NULL);

            INSERT INTO payments.PaymentMethods (PaymentMethodId, PaymentProviderAccountId)
            VALUES ('b2000000-0000-0000-0000-000000000020', 'b2000000-0000-0000-0000-000000000010');

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey, ExternalReference)
            VALUES
                ('b2000000-0000-0000-0000-000000000030', 'b2000000-0000-0000-0000-000000000020',
                 'b2000000-0000-0000-0000-000000000010', 'b2000000-0000-0000-0000-0000000000f1', 'EXT-1');

            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PaymentProviderAccountId, Environment, EffectiveFromUtc)
            VALUES
                ('b2000000-0000-0000-0000-000000000040', 'b2000000-0000-0000-0000-000000000010', 2, '2026-01-01T00:00:00');

            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PaymentProviderAccountId, ProviderEventId)
            VALUES
                ('b2000000-0000-0000-0000-000000000050', 'b2000000-0000-0000-0000-000000000010', 'EVT-1');

            INSERT INTO payments.PaymentAttempts
                (PaymentAttemptId, PaymentTransactionId, PaymentProviderAccountId, AttemptNumber)
            VALUES
                ('b2000000-0000-0000-0000-000000000060', 'b2000000-0000-0000-0000-000000000030',
                 'b2000000-0000-0000-0000-000000000010', 1);

            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, PaymentProviderAccountId, SettlementReference)
            VALUES
                ('b2000000-0000-0000-0000-000000000070', 'b2000000-0000-0000-0000-000000000010', 'SETTLE-1');
            """);

        // (PaymentProviderId, AccountCode) فريد داخل المزوّد.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment)
            VALUES ('b2000000-0000-0000-0000-000000000012', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-PROD', 1);
            """);

        // الفهرس المُرشّح (PaymentProviderId, Environment, MerchantAccountReference): تكرار المعرّف التاجر يُرفض.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment, MerchantAccountReference)
            VALUES ('b2000000-0000-0000-0000-000000000013', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-PROD-2', 2, 'MERCH-A');
            """);

        // المعرّف التاجر NULL خارج الفهرس المُرشّح: حسابان بلا معرّف تاجر في نفس البيئة مقبولان.
        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviderAccounts
                (PaymentProviderAccountId, PaymentProviderId, AccountCode, Environment)
            VALUES
                ('b2000000-0000-0000-0000-000000000014', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-PROD-3', 2),
                ('b2000000-0000-0000-0000-000000000015', 'b2000000-0000-0000-0000-000000000001', 'ACC-A-PROD-4', 2);
            """);

        // (PaymentProviderAccountId, EffectiveFromUtc) فريد على التهيئة.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PaymentProviderAccountId, Environment, EffectiveFromUtc)
            VALUES ('b2000000-0000-0000-0000-000000000041', 'b2000000-0000-0000-0000-000000000010', 2, '2026-01-01T00:00:00');
            """);

        // (PaymentProviderAccountId, ProviderEventId) فريد على حدث المزوّد.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PaymentProviderAccountId, ProviderEventId)
            VALUES ('b2000000-0000-0000-0000-000000000051', 'b2000000-0000-0000-0000-000000000010', 'EVT-1');
            """);

        // (PaymentTransactionId, AttemptNumber) فريد داخل المحاولة الواحدة.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts
                (PaymentAttemptId, PaymentTransactionId, PaymentProviderAccountId, AttemptNumber)
            VALUES ('b2000000-0000-0000-0000-000000000061', 'b2000000-0000-0000-0000-000000000030',
                    'b2000000-0000-0000-0000-000000000010', 1);
            """);

        // (PaymentProviderAccountId, SettlementReference) فريد على التسوية.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, PaymentProviderAccountId, SettlementReference)
            VALUES ('b2000000-0000-0000-0000-000000000071', 'b2000000-0000-0000-0000-000000000010', 'SETTLE-1');
            """);

        // IdempotencyKey فريد داخل سلطة المعاملات (TD-21 §4.1).
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey, ExternalReference)
            VALUES ('b2000000-0000-0000-0000-000000000031', 'b2000000-0000-0000-0000-000000000020',
                    'b2000000-0000-0000-0000-000000000010', 'b2000000-0000-0000-0000-0000000000f1', 'EXT-2');
            """);

        // الفهرس المُرشّح (PaymentProviderAccountId, ExternalReference): تكرار المرجع الخارجي داخل نفس الحساب يُرفض.
        await AssertUniqueViolationAsync(database, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey, ExternalReference)
            VALUES ('b2000000-0000-0000-0000-000000000032', 'b2000000-0000-0000-0000-000000000020',
                    'b2000000-0000-0000-0000-000000000010', 'b2000000-0000-0000-0000-0000000000f2', 'EXT-1');
            """);

        // الصفوف خارج شرط الفهرس المُرشّح مقبولة: مرجع خارجي NULL، ومعامل بدون حساب مزوّد.
        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, PaymentMethodId, PaymentProviderAccountId, IdempotencyKey, ExternalReference)
            VALUES
                ('b2000000-0000-0000-0000-000000000033', 'b2000000-0000-0000-0000-000000000020',
                 'b2000000-0000-0000-0000-000000000010', 'b2000000-0000-0000-0000-0000000000f3', NULL),
                ('b2000000-0000-0000-0000-000000000034', 'b2000000-0000-0000-0000-000000000020',
                 NULL, 'b2000000-0000-0000-0000-0000000000f4', 'EXT-1');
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
