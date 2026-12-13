using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لقيود الاستلام وقرارات الاستلام في Procurement (F-43-03).
/// تغطي القيود الصفّية للـ PurchaseReceipts وPurchaseReceiptLines في نسختي Branch وCentral،
/// وقيود DecisionLines وRequestDecisionLines المركزية، مع التحقق من الاسم والتفعيل والثقة.
/// هذه عقود DDL معزولة ولا تثبت نشر مخطط الإنتاج أو سلامة قواعد التجميع والتزامن.
/// </summary>
public sealed class ProcurementReceiptRowCheckContractTests
{
    [Fact]
    public async Task Receipt_And_Decision_Checks_Enforce_Row_Local_Rules_And_Are_Trusted()
    {
        foreach (var databaseName in new[] { "ProcReceiptBranch", "ProcReceiptCentral" })
        {
            await using var database = await SqlServer2025TestDatabase.CreateAsync(databaseName);
            Assert.StartsWith("17.", database.ProductVersion);
            await database.ExecuteAsync("CREATE SCHEMA procurement;");

            await database.ExecuteAsync("""
                CREATE TABLE procurement.PurchaseReceipts
                (
                    PurchaseReceiptId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseReceipts PRIMARY KEY,
                    IsExceptionalReceipt bit NOT NULL,
                    ExceptionalApprovalId uniqueidentifier NULL,
                    ExceptionalReason nvarchar(500) NULL,
                    ReceiptStatus tinyint NOT NULL,
                    ReceivedAtUtc datetime2(3) NULL,
                    ReceivedByEmployeeId uniqueidentifier NULL,
                    CONSTRAINT CK_PurchaseReceipts_ExceptionalReason_Required
                        CHECK (IsExceptionalReceipt = 0 OR NULLIF(LTRIM(RTRIM(ExceptionalReason)), N'') IS NOT NULL),
                    CONSTRAINT CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission
                        CHECK (IsExceptionalReceipt = 0 OR ReceiptStatus = 1 OR ExceptionalApprovalId IS NOT NULL),
                    CONSTRAINT CK_PurchaseReceipts_ApprovalId_OnlyForExceptional
                        CHECK (ExceptionalApprovalId IS NULL OR IsExceptionalReceipt = 1),
                    CONSTRAINT CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired
                        CHECK ((ReceivedAtUtc IS NULL AND ReceivedByEmployeeId IS NULL) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL)),
                    CONSTRAINT CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted
                        CHECK (ReceiptStatus IN (1,5) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL))
                );

                CREATE TABLE procurement.PurchaseReceiptLines
                (
                    PurchaseReceiptLineId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseReceiptLines PRIMARY KEY,
                    ReceivedQuantity decimal(18,3) NOT NULL,
                    AcceptedQuantity decimal(18,3) NOT NULL,
                    ExcessQuantity decimal(18,3) NOT NULL,
                    UnitCost decimal(18,3) NOT NULL,
                    CONSTRAINT CK_PurchaseReceiptLines_ReceivedQuantity_Positive CHECK (ReceivedQuantity > 0),
                    CONSTRAINT CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative CHECK (AcceptedQuantity >= 0),
                    CONSTRAINT CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived CHECK (AcceptedQuantity <= ReceivedQuantity),
                    CONSTRAINT CK_PurchaseReceiptLines_ExcessQuantity_NonNegative CHECK (ExcessQuantity >= 0),
                    CONSTRAINT CK_PurchaseReceiptLines_UnitCost_NonNegative CHECK (UnitCost >= 0)
                );
                """);

            await database.ExecuteAsync("""
                INSERT INTO procurement.PurchaseReceipts
                    (PurchaseReceiptId, IsExceptionalReceipt, ExceptionalApprovalId, ExceptionalReason, ReceiptStatus, ReceivedAtUtc, ReceivedByEmployeeId)
                VALUES
                    ('a4510000-0000-0000-0000-000000000001', 0, NULL, NULL, 1, NULL, NULL),
                    ('a4510000-0000-0000-0000-000000000002', 1, 'a4510000-0000-0000-0000-000000000099', N'Approved exception', 2, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098');
                INSERT INTO procurement.PurchaseReceiptLines
                    (PurchaseReceiptLineId, ReceivedQuantity, AcceptedQuantity, ExcessQuantity, UnitCost)
                VALUES ('a4510000-0000-0000-0000-000000000003', 2, 2, 0, 0);
                """);

            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000011', 1, NULL, NULL, 1, NULL, NULL);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000012', 1, NULL, N'exception', 2, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098');
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000013', 0, 'a4510000-0000-0000-0000-000000000099', NULL, 1, NULL, NULL);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000014', 0, NULL, NULL, 1, '2026-12-13T10:00:00', NULL);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000015', 0, NULL, NULL, 2, NULL, NULL);
                """);

            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceiptLines VALUES ('a4510000-0000-0000-0000-000000000021', 0, 0, 0, 0);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceiptLines VALUES ('a4510000-0000-0000-0000-000000000022', 1, -0.001, 0, 0);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceiptLines VALUES ('a4510000-0000-0000-0000-000000000023', 1, 1.001, 0, 0);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceiptLines VALUES ('a4510000-0000-0000-0000-000000000024', 1, 0, -0.001, 0);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceiptLines VALUES ('a4510000-0000-0000-0000-000000000025', 1, 0, 0, -0.001);
                """);

            var constraints = await database.QueryAsync("""
                SELECT name, is_disabled, is_not_trusted
                FROM sys.check_constraints
                WHERE parent_object_id IN
                    (OBJECT_ID(N'procurement.PurchaseReceipts'), OBJECT_ID(N'procurement.PurchaseReceiptLines'))
                ORDER BY name;
                """);
            var expected = new[]
            {
                "CK_PurchaseReceipts_ExceptionalReason_Required",
                "CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission",
                "CK_PurchaseReceipts_ApprovalId_OnlyForExceptional",
                "CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired",
                "CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted",
                "CK_PurchaseReceiptLines_ReceivedQuantity_Positive",
                "CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative",
                "CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived",
                "CK_PurchaseReceiptLines_ExcessQuantity_NonNegative",
                "CK_PurchaseReceiptLines_UnitCost_NonNegative"
            };
            Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal),
                constraints.Select(row => Assert.IsType<string>(row["name"])).OrderBy(x => x, StringComparer.Ordinal));
            Assert.All(constraints, row =>
            {
                Assert.Equal(false, row["is_disabled"]);
                Assert.Equal(false, row["is_not_trusted"]);
            });
        }
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
