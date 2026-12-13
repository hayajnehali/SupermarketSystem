using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لقيود SupplierReturnLines في Branch/Central
/// وقيود تعويض/تسوية المورد في Central.
/// </summary>
public sealed class SupplierReturnRowLocalChecksContractTests
{
    [Fact]
    public async Task Branch_and_central_supplier_return_line_checks_enforce_positive_quantity_and_nonnegative_cost()
    {
        await using var branchDb = await CreateSupplierReturnLineDatabaseAsync("BranchSupplierReturnLineChecks");
        await using var centralDb = await CreateSupplierReturnLineDatabaseAsync("CentralSupplierReturnLineChecks");

        await AssertSupplierReturnLineChecksAsync(branchDb);
        await AssertSupplierReturnLineChecksAsync(centralDb);
    }

    [Fact]
    public async Task Central_supplier_return_settlement_checks_enforce_method_amount_and_confirmation_evidence()
    {
        await using var db = await SqlServer2025TestDatabase.CreateAsync("CentralSupplierReturnSettlementChecks");
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA procurement;");
        await db.ExecuteAsync(SettlementSchema);

        await db.ExecuteAsync("""
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES
              ('c7100000-0000-0000-0000-000000000001', 1, 10.000, 1), -- Refund: positive amount
              ('c7100000-0000-0000-0000-000000000002', 2, NULL, 1), -- Replacement: no amount
              ('c7100000-0000-0000-0000-000000000003', 3, 5.000, 1), -- CreditNote: positive amount
              ('c7100000-0000-0000-0000-000000000004', 4, NULL, 1), -- AgreedPerCase: optional amount
              ('c7100000-0000-0000-0000-000000000005', 4, 7.000, 1); -- AgreedPerCase: positive amount

            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus,
               SupplierReference, SettledAtUtc, ConfirmedByUserId)
            VALUES
              ('c7100000-0000-0000-0000-000000000006', 1, 12.000, 2,
               N'REF-2026-001', '2026-12-13T11:00:00.000',
               'c7200000-0000-0000-0000-000000000001');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000007', 1, NULL, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000008', 1, 0.000, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000009', 2, 1.000, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000010', 4, 0.000, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000011', 5, NULL, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus)
            VALUES ('c7100000-0000-0000-0000-000000000012', 1, 1.000, 4);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus,
               SupplierReference, SettledAtUtc, ConfirmedByUserId)
            VALUES
              ('c7100000-0000-0000-0000-000000000013', 1, 1.000, 2,
               NULL, '2026-12-13T11:00:00.000', 'c7200000-0000-0000-0000-000000000002');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus,
               SupplierReference, SettledAtUtc, ConfirmedByUserId)
            VALUES
              ('c7100000-0000-0000-0000-000000000014', 1, 1.000, 2,
               N'  ', '2026-12-13T11:00:00.000', 'c7200000-0000-0000-0000-000000000003');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus,
               SupplierReference, ConfirmedByUserId)
            VALUES
              ('c7100000-0000-0000-0000-000000000015', 1, 1.000, 2,
               N'REF-2026-002', 'c7200000-0000-0000-0000-000000000004');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnSettlements
              (SupplierReturnSettlementId, CompensationMethod, SettlementAmount, SettlementStatus,
               SupplierReference, SettledAtUtc)
            VALUES
              ('c7100000-0000-0000-0000-000000000016', 1, 1.000, 2,
               N'REF-2026-003', '2026-12-13T11:00:00.000');
            """);

        await AssertCheckConstraintsTrustedAsync(db,
            "CK_SupplierReturnSettlements_CompensationMethod_Code",
            "CK_SupplierReturnSettlements_SettlementStatus_Code",
            "CK_SupplierReturnSettlements_SettlementAmount_ByMethod",
            "CK_SupplierReturnSettlements_Confirmed_RequiresEvidence");
    }

    private static async Task<SqlServer2025TestDatabase> CreateSupplierReturnLineDatabaseAsync(string databaseName)
    {
        var db = await SqlServer2025TestDatabase.CreateAsync(databaseName);
        Assert.StartsWith("17.", db.ProductVersion);
        await db.ExecuteAsync("CREATE SCHEMA procurement;");
        await db.ExecuteAsync(SupplierReturnLineSchema);
        return db;
    }

    private static async Task AssertSupplierReturnLineChecksAsync(SqlServer2025TestDatabase db)
    {
        await db.ExecuteAsync("""
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason, ReturnReasonDetails)
            VALUES
              ('c7300000-0000-0000-0000-000000000001', 1.000, 0.000, 1, NULL),
              ('c7300000-0000-0000-0000-000000000005', 2.000, 1.250, 7, N'Other approved reason');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason)
            VALUES ('c7300000-0000-0000-0000-000000000002', 0.000, 1.000, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason)
            VALUES ('c7300000-0000-0000-0000-000000000003', -1.000, 1.000, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason)
            VALUES ('c7300000-0000-0000-0000-000000000004', 1.000, -0.001, 1);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason)
            VALUES ('c7300000-0000-0000-0000-000000000006', 1.000, 1.000, 8);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason, ReturnReasonDetails)
            VALUES ('c7300000-0000-0000-0000-000000000007', 1.000, 1.000, 7, NULL);
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason, ReturnReasonDetails)
            VALUES ('c7300000-0000-0000-0000-000000000008', 1.000, 1.000, 7, N'  ');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT procurement.SupplierReturnLines
              (SupplierReturnLineId, ReturnQuantity, UnitCostSnapshot, ReturnReason, ReturnReasonDetails)
            VALUES ('c7300000-0000-0000-0000-000000000009', 1.000, 1.000, 1, N'Not applicable');
            """);

        await AssertCheckConstraintsTrustedAsync(db,
            "CK_SupplierReturnLines_ReturnQuantity_Positive",
            "CK_SupplierReturnLines_UnitCostSnapshot_NonNegative",
            "CK_SupplierReturnLines_ReturnReason_Code",
            "CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther");
    }

    private static async Task AssertSqlViolationAsync(SqlServer2025TestDatabase db, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => db.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    private static async Task AssertCheckConstraintsTrustedAsync(SqlServer2025TestDatabase db, params string[] names)
    {
        var rows = await db.QueryAsync("""
            SELECT name AS ConstraintName, is_disabled AS IsDisabled, is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints
            WHERE name IN
              ('CK_SupplierReturnLines_ReturnQuantity_Positive',
               'CK_SupplierReturnLines_UnitCostSnapshot_NonNegative',
               'CK_SupplierReturnLines_ReturnReason_Code',
               'CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther',
               'CK_SupplierReturnSettlements_CompensationMethod_Code',
               'CK_SupplierReturnSettlements_SettlementStatus_Code',
               'CK_SupplierReturnSettlements_SettlementAmount_ByMethod',
               'CK_SupplierReturnSettlements_Confirmed_RequiresEvidence');
            """);
        Assert.Equal(names.Length, rows.Count);
        foreach (var name in names)
        {
            var row = Assert.Single(rows.Where(x => x["ConstraintName"]?.ToString() == name));
            Assert.False(Convert.ToBoolean(row["IsDisabled"]));
            Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
        }
    }

    private const string SupplierReturnLineSchema = """
        CREATE TABLE procurement.SupplierReturnLines
        (
            SupplierReturnLineId uniqueidentifier NOT NULL CONSTRAINT PK_SupplierReturnLineChecks PRIMARY KEY,
            ReturnQuantity decimal(18,3) NOT NULL,
            UnitCostSnapshot decimal(18,3) NOT NULL,
            ReturnReason tinyint NOT NULL,
            ReturnReasonDetails nvarchar(500) NULL,
            CONSTRAINT CK_SupplierReturnLines_ReturnQuantity_Positive CHECK (ReturnQuantity > 0),
            CONSTRAINT CK_SupplierReturnLines_UnitCostSnapshot_NonNegative CHECK (UnitCostSnapshot >= 0),
            CONSTRAINT CK_SupplierReturnLines_ReturnReason_Code CHECK (ReturnReason IN (1,2,3,4,5,6,7)),
            CONSTRAINT CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther CHECK
            (
                (ReturnReason = 7 AND NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ReturnReasonDetails, N' ', N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), NCHAR(160), N''), N'') IS NOT NULL)
                OR (ReturnReason <> 7 AND ReturnReasonDetails IS NULL)
            )
        );
        """;

    private const string SettlementSchema = """
        CREATE TABLE procurement.SupplierReturnSettlements
        (
            SupplierReturnSettlementId uniqueidentifier NOT NULL CONSTRAINT PK_SupplierReturnSettlements PRIMARY KEY,
            CompensationMethod tinyint NOT NULL,
            SettlementAmount decimal(18,3) NULL,
            SupplierReference nvarchar(150) NULL,
            SettledAtUtc datetime2(3) NULL,
            ConfirmedByUserId uniqueidentifier NULL,
            SettlementStatus tinyint NOT NULL,
            CONSTRAINT CK_SupplierReturnSettlements_CompensationMethod_Code CHECK (CompensationMethod IN (1,2,3,4)),
            CONSTRAINT CK_SupplierReturnSettlements_SettlementStatus_Code CHECK (SettlementStatus IN (1,2,3)),
            CONSTRAINT CK_SupplierReturnSettlements_SettlementAmount_ByMethod CHECK
            (
                (CompensationMethod IN (1,3) AND SettlementAmount IS NOT NULL AND SettlementAmount > 0)
                OR (CompensationMethod = 2 AND SettlementAmount IS NULL)
                OR (CompensationMethod = 4 AND (SettlementAmount IS NULL OR SettlementAmount > 0))
            ),
            CONSTRAINT CK_SupplierReturnSettlements_Confirmed_RequiresEvidence CHECK
            (
                SettlementStatus <> 2
                OR
                (NULLIF(LTRIM(RTRIM(SupplierReference)), N'') IS NOT NULL
                 AND SettledAtUtc IS NOT NULL
                 AND ConfirmedByUserId IS NOT NULL)
            )
        );
        """;
}
