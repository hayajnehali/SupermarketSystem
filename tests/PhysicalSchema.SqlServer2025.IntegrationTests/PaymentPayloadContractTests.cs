using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقود تنسيق وإصدار وحجم بيانات مزودي الدفع والتسويات (F-47-07).
/// </summary>
public sealed class PaymentPayloadContractTests
{
    [Fact]
    public async Task Supported_Currencies_Must_Be_A_Versioned_Bounded_Json_Array()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("PaymentCurrenciesPayload");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentProviders
            (
                PaymentProviderId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviders PRIMARY KEY,
                SupportedCurrencies nvarchar(max) NULL,
                SupportedCurrenciesSchemaVersion smallint NULL,
                CONSTRAINT CK_PaymentProviders_SupportedCurrencies_Representation CHECK
                (
                    (SupportedCurrencies IS NULL AND SupportedCurrenciesSchemaVersion IS NULL)
                    OR
                    (SupportedCurrencies IS NOT NULL
                     AND SupportedCurrenciesSchemaVersion = 1
                     AND ISJSON(SupportedCurrencies, ARRAY) = 1
                     AND DATALENGTH(SupportedCurrencies) <= 4096)
                )
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES
                ('91000000-0000-0000-0000-000000000001', NULL, NULL),
                ('91000000-0000-0000-0000-000000000002', N'["JOD","USD"]', 1);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES ('91000000-0000-0000-0000-000000000003', N'["JOD"]', 2);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES ('91000000-0000-0000-0000-000000000004', N'{"currency":"JOD"}', 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES ('91000000-0000-0000-0000-000000000005', N'["JOD"', 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES ('91000000-0000-0000-0000-000000000006', NULL, 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviders
                (PaymentProviderId, SupportedCurrencies, SupportedCurrenciesSchemaVersion)
            VALUES ('91000000-0000-0000-0000-000000000007', REPLICATE(CONVERT(nvarchar(max), N'a'), 2049), 1);
            """);
    }

    [Fact]
    public async Task Public_Configuration_Must_Be_A_Versioned_Bounded_Json_Object()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("PaymentPublicConfiguration");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentProviderConfigurations
            (
                PaymentProviderConfigurationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderConfigurations PRIMARY KEY,
                PublicConfiguration nvarchar(max) NULL,
                PublicConfigurationSchemaVersion smallint NULL,
                CONSTRAINT CK_PaymentProviderConfigurations_PublicConfiguration_Representation CHECK
                (
                    (PublicConfiguration IS NULL AND PublicConfigurationSchemaVersion IS NULL)
                    OR
                    (PublicConfiguration IS NOT NULL
                     AND PublicConfigurationSchemaVersion = 1
                     AND ISJSON(PublicConfiguration, OBJECT) = 1
                     AND DATALENGTH(PublicConfiguration) <= 16384)
                )
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PublicConfiguration, PublicConfigurationSchemaVersion)
            VALUES
                ('92000000-0000-0000-0000-000000000001', NULL, NULL),
                ('92000000-0000-0000-0000-000000000002', N'{"mode":"hosted"}', 1);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PublicConfiguration, PublicConfigurationSchemaVersion)
            VALUES ('92000000-0000-0000-0000-000000000003', N'{"mode":"hosted"}', 2);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PublicConfiguration, PublicConfigurationSchemaVersion)
            VALUES ('92000000-0000-0000-0000-000000000004', N'["not-an-object"]', 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PublicConfiguration, PublicConfigurationSchemaVersion)
            VALUES ('92000000-0000-0000-0000-000000000005', N'{invalid}', 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, PublicConfiguration, PublicConfigurationSchemaVersion)
            VALUES ('92000000-0000-0000-0000-000000000006', REPLICATE(CONVERT(nvarchar(max), N'a'), 8193), 1);
            """);
    }

    [Fact]
    public async Task Provider_Event_Must_Respect_Format_Version_And_Sanitized_Size_Contracts()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("PaymentProviderEventPayload");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentProviderEvents
            (
                PaymentProviderEventId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderEvents PRIMARY KEY,
                PayloadFormat nvarchar(10) NOT NULL,
                AdapterSchemaVersion nvarchar(40) NOT NULL,
                ProviderSchemaVersion nvarchar(40) NULL,
                SanitizedPayload nvarchar(max) NULL,
                CONSTRAINT CK_PaymentProviderEvents_PayloadFormat_Code
                    CHECK (PayloadFormat IN (N'JSON', N'XML', N'TEXT')),
                CONSTRAINT CK_PaymentProviderEvents_SanitizedPayload_Representation
                    CHECK
                    (
                        (SanitizedPayload IS NULL OR DATALENGTH(SanitizedPayload) <= 65536)
                        AND
                        (PayloadFormat <> N'JSON' OR SanitizedPayload IS NULL OR ISJSON(SanitizedPayload, OBJECT) = 1)
                    ),
                CONSTRAINT CK_PaymentProviderEvents_AdapterSchemaVersion_Valid
                    CHECK
                    (
                        LEN(LTRIM(RTRIM(AdapterSchemaVersion))) > 0
                        AND (ProviderSchemaVersion IS NULL OR LEN(LTRIM(RTRIM(ProviderSchemaVersion))) > 0)
                    )
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, ProviderSchemaVersion, SanitizedPayload)
            VALUES
                ('93000000-0000-0000-0000-000000000001', N'JSON', N'1.0', N'2026-01', N'{"event":"paid"}'),
                ('93000000-0000-0000-0000-000000000002', N'XML', N'1.0', NULL, N'<event>paid</event>'),
                ('93000000-0000-0000-0000-000000000003', N'TEXT', N'1.0', NULL, N'event=paid'),
                ('93000000-0000-0000-0000-000000000004', N'JSON', N'1.0', NULL, NULL);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, SanitizedPayload)
            VALUES ('93000000-0000-0000-0000-000000000005', N'YAML', N'1.0', N'event: paid');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, SanitizedPayload)
            VALUES ('93000000-0000-0000-0000-000000000006', N'JSON', N'1.0', N'["array-not-object"]');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, SanitizedPayload)
            VALUES ('93000000-0000-0000-0000-000000000007', N'JSON', N'1.0', N'{malformed}');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, SanitizedPayload)
            VALUES ('93000000-0000-0000-0000-000000000008', N'XML', N'1.0', REPLICATE(CONVERT(nvarchar(max), N'x'), 32769));
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, ProviderSchemaVersion)
            VALUES ('93000000-0000-0000-0000-000000000009', N'TEXT', N'   ', NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentProviderEvents
                (PaymentProviderEventId, PayloadFormat, AdapterSchemaVersion, ProviderSchemaVersion)
            VALUES ('93000000-0000-0000-0000-000000000010', N'TEXT', N'1.0', N'  ');
            """);
    }

    [Fact]
    public async Task Reconciliation_Metadata_Must_Be_A_Versioned_Bounded_Json_Object()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("PaymentReconciliationMetadata");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA payments;");
        await database.ExecuteAsync("""
            CREATE TABLE payments.PaymentReconciliations
            (
                PaymentReconciliationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliations PRIMARY KEY,
                SanitizedImportMetadata nvarchar(max) NULL,
                ImportMetadataSchemaVersion smallint NULL,
                CONSTRAINT CK_PaymentReconciliations_ImportMetadata_Representation CHECK
                (
                    (SanitizedImportMetadata IS NULL AND ImportMetadataSchemaVersion IS NULL)
                    OR
                    (SanitizedImportMetadata IS NOT NULL
                     AND ImportMetadataSchemaVersion = 1
                     AND ISJSON(SanitizedImportMetadata, OBJECT) = 1
                     AND DATALENGTH(SanitizedImportMetadata) <= 16384)
                )
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, SanitizedImportMetadata, ImportMetadataSchemaVersion)
            VALUES
                ('94000000-0000-0000-0000-000000000001', NULL, NULL),
                ('94000000-0000-0000-0000-000000000002', N'{"parser":"v1"}', 1);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, SanitizedImportMetadata, ImportMetadataSchemaVersion)
            VALUES ('94000000-0000-0000-0000-000000000003', N'{"parser":"v1"}', 2);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, SanitizedImportMetadata, ImportMetadataSchemaVersion)
            VALUES ('94000000-0000-0000-0000-000000000004', N'["array-not-object"]', 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliations
                (PaymentReconciliationId, SanitizedImportMetadata, ImportMetadataSchemaVersion)
            VALUES ('94000000-0000-0000-0000-000000000005', REPLICATE(CONVERT(nvarchar(max), N'a'), 8193), 1);
            """);
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
