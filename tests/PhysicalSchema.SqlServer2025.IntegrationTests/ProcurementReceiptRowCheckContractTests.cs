using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 للقيود الصفّية الخاصة باستلام المشتريات في Procurement (F-43-03).
/// تغطي قيود PurchaseReceipts وPurchaseReceiptLines في نسختي Branch وCentral،
/// وقيود قرارات PurchaseRequest وPurchaseReceipt في Central، مع التحقق من الأسماء والتفعيل والثقة.
/// هذه عقود DDL معزولة ولا تثبت نشر مخطط الإنتاج أو سلامة قواعد التجميع والتزامن.
/// </summary>
public sealed class ProcurementReceiptRowCheckContractTests
{
    [Fact]
    public async Task Receipt_Row_Local_Checks_Enforce_Rules_And_Are_Trusted()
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
                    CONSTRAINT CK_PurchaseReceipts_ReceiptStatus_Code CHECK (ReceiptStatus IN (1,2,3,4,5)),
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
                    ('a4510000-0000-0000-0000-000000000002', 1, 'a4510000-0000-0000-0000-000000000099', N'Approved exception', 2, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098'),
                ('a4510000-0000-0000-0000-000000000004', 0, NULL, NULL, 3, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098'),
                ('a4510000-0000-0000-0000-000000000005', 0, NULL, NULL, 4, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098'),
                ('a4510000-0000-0000-0000-000000000006', 0, NULL, NULL, 5, '2026-12-13T10:00:00', 'a4510000-0000-0000-0000-000000000098');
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
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000016', 0, NULL, NULL, 0, NULL, NULL);
                """);
            await AssertCheckViolationAsync(database, """
                INSERT INTO procurement.PurchaseReceipts
                VALUES ('a4510000-0000-0000-0000-000000000017', 0, NULL, NULL, 6, NULL, NULL);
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
                "CK_PurchaseReceipts_ReceiptStatus_Code",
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


    [Fact]
    public async Task Central_Procurement_Decision_Checks_Enforce_Exact_Codes_And_Quantity_Rules()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcDecisionChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA procurement;");

        await database.ExecuteAsync("""
            CREATE TABLE procurement.PurchaseRequestDecisions
            (
                PurchaseRequestDecisionId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseRequestDecisions PRIMARY KEY,
                PurchaseRequestId uniqueidentifier NOT NULL,
                Decision tinyint NOT NULL,
                Reason nvarchar(1000) NOT NULL,
                DecidedByUserId uniqueidentifier NOT NULL,
                DecidedAtUtc datetime2(3) NOT NULL,
                RowVersion rowversion NOT NULL,
                CONSTRAINT CK_PurchaseRequestDecisions_Decision_Code CHECK (Decision IN (1,2,3))
            );

            CREATE TABLE procurement.PurchaseRequestDecisionLines
            (
                PurchaseRequestDecisionLineId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseRequestDecisionLines PRIMARY KEY,
                PurchaseRequestId uniqueidentifier NOT NULL,
                PurchaseRequestDecisionId uniqueidentifier NOT NULL,
                PurchaseRequestLineId uniqueidentifier NOT NULL,
                ApprovedQuantity decimal(18,3) NULL,
                LineDecision tinyint NOT NULL,
                Reason nvarchar(500) NULL,
                RowVersion rowversion NOT NULL,
                CONSTRAINT CK_PurchaseRequestDecisionLines_LineDecision_Code CHECK (LineDecision IN (1,2,3)),
                CONSTRAINT CK_PurchaseRequestDecisionLines_ApprovedQuantity_Valid
                    CHECK ((LineDecision = 2 AND ApprovedQuantity IS NULL) OR (LineDecision IN (1,3) AND ApprovedQuantity IS NOT NULL AND ApprovedQuantity >= 0))
            );

            CREATE TABLE procurement.PurchaseReceiptDecisions
            (
                PurchaseReceiptDecisionId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseReceiptDecisions PRIMARY KEY,
                PurchaseReceiptId uniqueidentifier NOT NULL,
                Decision tinyint NOT NULL,
                DecisionType tinyint NOT NULL,
                Reason nvarchar(1000) NOT NULL,
                DecidedByUserId uniqueidentifier NOT NULL,
                DecidedAtUtc datetime2(3) NOT NULL,
                RowVersion rowversion NOT NULL,
                CONSTRAINT CK_PurchaseReceiptDecisions_Decision_Code CHECK (Decision IN (1,2,3)),
                CONSTRAINT CK_PurchaseReceiptDecisions_DecisionType_Code CHECK (DecisionType IN (1,2,3))
            );

            CREATE TABLE procurement.PurchaseReceiptDecisionLines
            (
                PurchaseReceiptDecisionLineId uniqueidentifier NOT NULL CONSTRAINT PK_Test_PurchaseReceiptDecisionLines PRIMARY KEY,
                PurchaseReceiptId uniqueidentifier NOT NULL,
                PurchaseReceiptDecisionId uniqueidentifier NOT NULL,
                PurchaseReceiptLineId uniqueidentifier NOT NULL,
                ApprovedExcessQuantity decimal(18,3) NOT NULL,
                Decision tinyint NOT NULL,
                Reason nvarchar(500) NULL,
                RowVersion rowversion NOT NULL,
                CONSTRAINT CK_PurchaseReceiptDecisionLines_Decision_Code CHECK (Decision IN (1,2)),
                CONSTRAINT CK_PurchaseReceiptDecisionLines_ApprovedExcessQuantity_NonNegative CHECK (ApprovedExcessQuantity >= 0),
                CONSTRAINT CK_PurchaseReceiptDecisionLines_RejectedQuantity_Zero
                    CHECK (Decision <> 2 OR ApprovedExcessQuantity = 0)
            );
            """);

        await database.ExecuteAsync("""
            INSERT INTO procurement.PurchaseRequestDecisions
                (PurchaseRequestDecisionId, PurchaseRequestId, Decision, Reason, DecidedByUserId, DecidedAtUtc)
            VALUES
                ('a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000101', 1, N'Approved', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00'),
                ('a4520000-0000-0000-0000-000000000005', 'a4520000-0000-0000-0000-000000000102', 2, N'Rejected', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00'),
                ('a4520000-0000-0000-0000-000000000006', 'a4520000-0000-0000-0000-000000000103', 3, N'Return for correction', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00');

            INSERT INTO procurement.PurchaseRequestDecisionLines
                (PurchaseRequestDecisionLineId, PurchaseRequestId, PurchaseRequestDecisionId, PurchaseRequestLineId, ApprovedQuantity, LineDecision)
            VALUES
                ('a4520000-0000-0000-0000-000000000002', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000301', 0, 1),
                ('a4520000-0000-0000-0000-000000000003', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000302', NULL, 2),
                ('a4520000-0000-0000-0000-000000000004', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000303', 0.001, 3);

            INSERT INTO procurement.PurchaseReceiptDecisions
                (PurchaseReceiptDecisionId, PurchaseReceiptId, Decision, DecisionType, Reason, DecidedByUserId, DecidedAtUtc)
            VALUES
                ('a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000111', 1, 1, N'Approved', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00'),
                ('a4520000-0000-0000-0000-000000000014', 'a4520000-0000-0000-0000-000000000112', 2, 2, N'Rejected', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00'),
                ('a4520000-0000-0000-0000-000000000015', 'a4520000-0000-0000-0000-000000000113', 3, 3, N'Return for correction', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00');

            INSERT INTO procurement.PurchaseReceiptDecisionLines
                (PurchaseReceiptDecisionLineId, PurchaseReceiptId, PurchaseReceiptDecisionId, PurchaseReceiptLineId, ApprovedExcessQuantity, Decision)
            VALUES
                ('a4520000-0000-0000-0000-000000000012', 'a4520000-0000-0000-0000-000000000111', 'a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000311', 0, 2),
                ('a4520000-0000-0000-0000-000000000013', 'a4520000-0000-0000-0000-000000000111', 'a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000312', 0.001, 1);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseRequestDecisions
                (PurchaseRequestDecisionId, PurchaseRequestId, Decision, Reason, DecidedByUserId, DecidedAtUtc)
            VALUES ('a4520000-0000-0000-0000-000000000021', 'a4520000-0000-0000-0000-000000000101', 4, N'Invalid', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseRequestDecisionLines
                (PurchaseRequestDecisionLineId, PurchaseRequestId, PurchaseRequestDecisionId, PurchaseRequestLineId, ApprovedQuantity, LineDecision)
            VALUES ('a4520000-0000-0000-0000-000000000022', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000304', NULL, 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseRequestDecisionLines
                (PurchaseRequestDecisionLineId, PurchaseRequestId, PurchaseRequestDecisionId, PurchaseRequestLineId, ApprovedQuantity, LineDecision)
            VALUES ('a4520000-0000-0000-0000-000000000023', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000305', -0.001, 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseRequestDecisionLines
                (PurchaseRequestDecisionLineId, PurchaseRequestId, PurchaseRequestDecisionId, PurchaseRequestLineId, ApprovedQuantity, LineDecision)
            VALUES ('a4520000-0000-0000-0000-000000000024', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000306', 0, 2);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseRequestDecisionLines
                (PurchaseRequestDecisionLineId, PurchaseRequestId, PurchaseRequestDecisionId, PurchaseRequestLineId, ApprovedQuantity, LineDecision)
            VALUES ('a4520000-0000-0000-0000-000000000025', 'a4520000-0000-0000-0000-000000000101', 'a4520000-0000-0000-0000-000000000001', 'a4520000-0000-0000-0000-000000000307', 0, 4);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseReceiptDecisions
                (PurchaseReceiptDecisionId, PurchaseReceiptId, Decision, DecisionType, Reason, DecidedByUserId, DecidedAtUtc)
            VALUES ('a4520000-0000-0000-0000-000000000031', 'a4520000-0000-0000-0000-000000000111', 4, 1, N'Invalid', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseReceiptDecisions
                (PurchaseReceiptDecisionId, PurchaseReceiptId, Decision, DecisionType, Reason, DecidedByUserId, DecidedAtUtc)
            VALUES ('a4520000-0000-0000-0000-000000000032', 'a4520000-0000-0000-0000-000000000111', 1, 4, N'Invalid', 'a4520000-0000-0000-0000-000000000201', '2026-12-14T10:00:00');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseReceiptDecisionLines
                (PurchaseReceiptDecisionLineId, PurchaseReceiptId, PurchaseReceiptDecisionId, PurchaseReceiptLineId, ApprovedExcessQuantity, Decision)
            VALUES ('a4520000-0000-0000-0000-000000000041', 'a4520000-0000-0000-0000-000000000111', 'a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000313', -0.001, 1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseReceiptDecisionLines
                (PurchaseReceiptDecisionLineId, PurchaseReceiptId, PurchaseReceiptDecisionId, PurchaseReceiptLineId, ApprovedExcessQuantity, Decision)
            VALUES ('a4520000-0000-0000-0000-000000000042', 'a4520000-0000-0000-0000-000000000111', 'a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000314', 0.001, 2);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseReceiptDecisionLines
                (PurchaseReceiptDecisionLineId, PurchaseReceiptId, PurchaseReceiptDecisionId, PurchaseReceiptLineId, ApprovedExcessQuantity, Decision)
            VALUES ('a4520000-0000-0000-0000-000000000043', 'a4520000-0000-0000-0000-000000000111', 'a4520000-0000-0000-0000-000000000011', 'a4520000-0000-0000-0000-000000000315', 0, 3);
            """);

        var constraints = await database.QueryAsync("""
            SELECT name, is_disabled, is_not_trusted
            FROM sys.check_constraints
            WHERE parent_object_id IN
            (
                OBJECT_ID(N'procurement.PurchaseRequestDecisions'),
                OBJECT_ID(N'procurement.PurchaseRequestDecisionLines'),
                OBJECT_ID(N'procurement.PurchaseReceiptDecisions'),
                OBJECT_ID(N'procurement.PurchaseReceiptDecisionLines')
            )
            ORDER BY name;
            """);
        var expected = new[]
        {
            "CK_PurchaseRequestDecisions_Decision_Code",
            "CK_PurchaseRequestDecisionLines_LineDecision_Code",
            "CK_PurchaseRequestDecisionLines_ApprovedQuantity_Valid",
            "CK_PurchaseReceiptDecisions_Decision_Code",
            "CK_PurchaseReceiptDecisions_DecisionType_Code",
            "CK_PurchaseReceiptDecisionLines_Decision_Code",
            "CK_PurchaseReceiptDecisionLines_ApprovedExcessQuantity_NonNegative",
            "CK_PurchaseReceiptDecisionLines_RejectedQuantity_Zero"
        };
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal),
            constraints.Select(row => Assert.IsType<string>(row["name"])).OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(constraints, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
