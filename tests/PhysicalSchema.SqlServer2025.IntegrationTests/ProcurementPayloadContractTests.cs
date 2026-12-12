using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقود JSON والحجم في Procurement (F-43-02).
/// تثبت CHECK predicates كما هي في TD-32C؛ التحقق من schemaVersion والخصائص والأنواع المسموحة
/// يبقى مسؤولية Application Layer ولا تدّعي هذه الاختبارات إثباته.
/// </summary>
public sealed class ProcurementPayloadContractTests
{
    [Fact]
    public async Task Procurement_Payload_Checks_Enforce_Json_Syntax_And_Exact_Byte_Limits()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcurementPayload");
        Assert.StartsWith("17.", database.ProductVersion);

        await database.ExecuteAsync("CREATE SCHEMA procurement;");

        await database.ExecuteAsync("""
            CREATE TABLE procurement.SupplierProductTerms
            (
                SupplierProductTermId uniqueidentifier NOT NULL
                    CONSTRAINT PK_SupplierProductTerms PRIMARY KEY,
                TermsPayload nvarchar(max) NULL,
                CONSTRAINT CK_SupplierProductTerms_TermsPayload_Json
                    CHECK (TermsPayload IS NULL OR ISJSON(TermsPayload, OBJECT) = 1),
                CONSTRAINT CK_SupplierProductTerms_TermsPayload_Size
                    CHECK (TermsPayload IS NULL OR DATALENGTH(TermsPayload) <= 32768)
            );

            CREATE TABLE procurement.SupplierReturnTerms
            (
                SupplierReturnTermId uniqueidentifier NOT NULL
                    CONSTRAINT PK_SupplierReturnTerms PRIMARY KEY,
                AcceptedReasons nvarchar(max) NULL,
                CONSTRAINT CK_SupplierReturnTerms_AcceptedReasons_Json
                    CHECK (AcceptedReasons IS NULL OR ISJSON(AcceptedReasons, OBJECT) = 1),
                CONSTRAINT CK_SupplierReturnTerms_AcceptedReasons_Size
                    CHECK (AcceptedReasons IS NULL OR DATALENGTH(AcceptedReasons) <= 16384)
            );

            CREATE TABLE procurement.PurchaseOrderRevisions
            (
                PurchaseOrderRevisionId uniqueidentifier NOT NULL
                    CONSTRAINT PK_PurchaseOrderRevisions PRIMARY KEY,
                SnapshotPayload nvarchar(max) NOT NULL,
                CONSTRAINT CK_PurchaseOrderRevisions_SnapshotPayload_Json
                    CHECK (ISJSON(SnapshotPayload, OBJECT) = 1),
                CONSTRAINT CK_PurchaseOrderRevisions_SnapshotPayload_Size
                    CHECK (DATALENGTH(SnapshotPayload) <= 1048576)
            );
            """);

        // Positive cases: optional NULLs, version-1 objects and exact byte boundaries.
        // nvarchar stores two bytes per character; all generated payloads are measured with DATALENGTH.
        await database.ExecuteAsync("""
            DECLARE @TermsPrefix nvarchar(max) = N'{"schemaVersion":1,"terms":{"padding":"';
            DECLARE @TermsSuffix nvarchar(max) = N'"}}';
            DECLARE @TermsAtLimit nvarchar(max) =
                @TermsPrefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    16384 - LEN(@TermsPrefix) - LEN(@TermsSuffix)) + @TermsSuffix;

            DECLARE @ReasonsPrefix nvarchar(max) = N'{"schemaVersion":1,"acceptedReasonCodes":[1],"padding":"';
            DECLARE @ReasonsSuffix nvarchar(max) = N'"}}';
            DECLARE @ReasonsAtLimit nvarchar(max) =
                @ReasonsPrefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    8192 - LEN(@ReasonsPrefix) - LEN(@ReasonsSuffix)) + @ReasonsSuffix;

            DECLARE @SnapshotPrefix nvarchar(max) = N'{"schemaVersion":1,"purchaseOrder":{},"lines":[{"padding":"';
            DECLARE @SnapshotSuffix nvarchar(max) = N'"}]}';
            DECLARE @SnapshotAtLimit nvarchar(max) =
                @SnapshotPrefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    524288 - LEN(@SnapshotPrefix) - LEN(@SnapshotSuffix)) + @SnapshotSuffix;

            IF DATALENGTH(@TermsAtLimit) <> 32768
                THROW 51000, 'TermsPayload fixture is not exactly 32768 bytes.', 1;
            IF DATALENGTH(@ReasonsAtLimit) <> 16384
                THROW 51001, 'AcceptedReasons fixture is not exactly 16384 bytes.', 1;
            IF DATALENGTH(@SnapshotAtLimit) <> 1048576
                THROW 51002, 'SnapshotPayload fixture is not exactly 1048576 bytes.', 1;

            INSERT INTO procurement.SupplierProductTerms (SupplierProductTermId, TermsPayload)
            VALUES
                ('a4300000-0000-0000-0000-000000000001', NULL),
                ('a4300000-0000-0000-0000-000000000002', N'{"schemaVersion":1,"terms":{}}'),
                ('a4300000-0000-0000-0000-000000000003', @TermsAtLimit);

            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, AcceptedReasons)
            VALUES
                ('a4300000-0000-0000-0000-000000000011', NULL),
                ('a4300000-0000-0000-0000-000000000012', N'{"schemaVersion":1,"acceptedReasonCodes":[1]}'),
                ('a4300000-0000-0000-0000-000000000013', @ReasonsAtLimit);

            INSERT INTO procurement.PurchaseOrderRevisions (PurchaseOrderRevisionId, SnapshotPayload)
            VALUES
                ('a4300000-0000-0000-0000-000000000021', N'{"schemaVersion":1,"purchaseOrder":{},"lines":[]}'),
                ('a4300000-0000-0000-0000-000000000022', @SnapshotAtLimit);
            """);

        // The approved payload shape is a JSON OBJECT, not merely any valid JSON value.
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductTerms (SupplierProductTermId, TermsPayload)
            VALUES ('a4300000-0000-0000-0000-000000000030', N'[]');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, AcceptedReasons)
            VALUES ('a4300000-0000-0000-0000-000000000030', N'[]');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrderRevisions (PurchaseOrderRevisionId, SnapshotPayload)
            VALUES ('a4300000-0000-0000-0000-000000000030', N'[]');
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductTerms (SupplierProductTermId, TermsPayload)
            VALUES ('a4300000-0000-0000-0000-000000000031', N'{malformed}');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, AcceptedReasons)
            VALUES ('a4300000-0000-0000-0000-000000000032', N'{malformed}');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrderRevisions (PurchaseOrderRevisionId, SnapshotPayload)
            VALUES ('a4300000-0000-0000-0000-000000000033', N'{malformed}');
            """);

        await AssertCheckViolationAsync(database, """
            DECLARE @Prefix nvarchar(max) = N'{"schemaVersion":1,"terms":{"padding":"';
            DECLARE @Suffix nvarchar(max) = N'"}}';
            DECLARE @Payload nvarchar(max) =
                @Prefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    16385 - LEN(@Prefix) - LEN(@Suffix)) + @Suffix;
            IF DATALENGTH(@Payload) <> 32770
                THROW 51003, 'TermsPayload over-limit fixture is not 32770 bytes.', 1;
            INSERT INTO procurement.SupplierProductTerms (SupplierProductTermId, TermsPayload)
            VALUES ('a4300000-0000-0000-0000-000000000041', @Payload);
            """);
        await AssertCheckViolationAsync(database, """
            DECLARE @Prefix nvarchar(max) = N'{"schemaVersion":1,"acceptedReasonCodes":[1],"padding":"';
            DECLARE @Suffix nvarchar(max) = N'"}}';
            DECLARE @Payload nvarchar(max) =
                @Prefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    8193 - LEN(@Prefix) - LEN(@Suffix)) + @Suffix;
            IF DATALENGTH(@Payload) <> 16386
                THROW 51004, 'AcceptedReasons over-limit fixture is not 16386 bytes.', 1;
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, AcceptedReasons)
            VALUES ('a4300000-0000-0000-0000-000000000042', @Payload);
            """);
        await AssertCheckViolationAsync(database, """
            DECLARE @Prefix nvarchar(max) = N'{"schemaVersion":1,"purchaseOrder":{},"lines":[{"padding":"';
            DECLARE @Suffix nvarchar(max) = N'"}]}';
            DECLARE @Payload nvarchar(max) =
                @Prefix + REPLICATE(CONVERT(nvarchar(max), N'x'),
                    524289 - LEN(@Prefix) - LEN(@Suffix)) + @Suffix;
            IF DATALENGTH(@Payload) <> 1048578
                THROW 51005, 'SnapshotPayload over-limit fixture is not 1048578 bytes.', 1;
            INSERT INTO procurement.PurchaseOrderRevisions (PurchaseOrderRevisionId, SnapshotPayload)
            VALUES ('a4300000-0000-0000-0000-000000000043', @Payload);
            """);

        var constraints = await database.QueryAsync("""
            SELECT cc.name, cc.is_disabled, cc.is_not_trusted
            FROM sys.check_constraints AS cc
            INNER JOIN sys.tables AS t ON t.object_id = cc.parent_object_id
            INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            WHERE s.name = N'procurement'
              AND t.name IN (N'SupplierProductTerms', N'SupplierReturnTerms', N'PurchaseOrderRevisions')
            ORDER BY cc.name;
            """);

        Assert.Equal(
            new[]
            {
                "CK_PurchaseOrderRevisions_SnapshotPayload_Json",
                "CK_PurchaseOrderRevisions_SnapshotPayload_Size",
                "CK_SupplierProductTerms_TermsPayload_Json",
                "CK_SupplierProductTerms_TermsPayload_Size",
                "CK_SupplierReturnTerms_AcceptedReasons_Json",
                "CK_SupplierReturnTerms_AcceptedReasons_Size"
            },
            constraints.Select(row => (string)row["name"]!).ToArray());
        Assert.All(constraints, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });

        var notNull = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync("""
            INSERT INTO procurement.PurchaseOrderRevisions (PurchaseOrderRevisionId, SnapshotPayload)
            VALUES ('a4300000-0000-0000-0000-000000000051', NULL);
            """));
        Assert.Equal(515, notNull.Number);
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
