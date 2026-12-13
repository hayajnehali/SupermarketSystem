using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لقيود CHECK الصفّية المسماة في Procurement (F-43-03).
/// تثبت قبول الحدود الصحيحة ورفض القيم غير الصحيحة، وتتحقق من أن القيود مفعّلة وموثوقة.
/// هذه عقود DDL معزولة وليست دليلاً على نشر مخطط الإنتاج أو EF Core/Migrations.
/// </summary>
public sealed class ProcurementRowLocalCheckContractTests
{
    [Fact]
    public async Task Procurement_Row_Local_Checks_Enforce_Approved_Boundaries_And_Are_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcurementRowChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA procurement;");

        await database.ExecuteAsync("""
            CREATE TABLE procurement.SupplierPayments
            (
                SupplierPaymentId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_SupplierPayments PRIMARY KEY,
                PaymentAmount decimal(18,3) NOT NULL,
                CONSTRAINT CK_SupplierPayments_PaymentAmount_Positive CHECK (PaymentAmount > 0)
            );

            CREATE TABLE procurement.SupplierPaymentAllocations
            (
                SupplierPaymentAllocationId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_SupplierPaymentAllocations PRIMARY KEY,
                AllocatedAmount decimal(18,3) NOT NULL,
                CONSTRAINT CK_SupplierPaymentAllocations_AllocatedAmount_Positive CHECK (AllocatedAmount > 0)
            );

            CREATE TABLE procurement.PurchaseOrders
            (
                PurchaseOrderId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_PurchaseOrders PRIMARY KEY,
                CurrentRevisionNumber int NULL,
                CONSTRAINT CK_PurchaseOrders_CurrentRevisionNumber_Valid
                    CHECK (CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1)
            );

            CREATE TABLE procurement.PurchaseOrderRevisions
            (
                PurchaseOrderRevisionId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_PurchaseOrderRevisions PRIMARY KEY,
                RevisionNumber int NOT NULL,
                SnapshotPayload nvarchar(max) NOT NULL,
                CONSTRAINT CK_PurchaseOrderRevisions_RevisionNumber_Positive CHECK (RevisionNumber >= 1),
                CONSTRAINT CK_PurchaseOrderRevisions_SnapshotPayload_Json CHECK (ISJSON(SnapshotPayload, OBJECT) = 1)
            );

            CREATE TABLE procurement.Suppliers
            (
                SupplierId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_Suppliers PRIMARY KEY,
                SupplierStatus tinyint NOT NULL,
                SuspensionReason nvarchar(500) NULL,
                ApprovedAtUtc datetime2(3) NULL,
                ApprovedByUserId uniqueidentifier NULL,
                SuspendedAtUtc datetime2(3) NULL,
                SuspendedByUserId uniqueidentifier NULL,
                CONSTRAINT CK_Suppliers_SuspensionReason_Required
                    CHECK (SupplierStatus <> 3 OR NULLIF(LTRIM(RTRIM(SuspensionReason)), N'') IS NOT NULL),
                CONSTRAINT CK_Suppliers_ApprovalActorTimestamp_Paired
                    CHECK ((ApprovedAtUtc IS NULL AND ApprovedByUserId IS NULL) OR (ApprovedAtUtc IS NOT NULL AND ApprovedByUserId IS NOT NULL)),
                CONSTRAINT CK_Suppliers_SuspensionActorTimestamp_Paired
                    CHECK ((SuspendedAtUtc IS NULL AND SuspendedByUserId IS NULL) OR (SuspendedAtUtc IS NOT NULL AND SuspendedByUserId IS NOT NULL))
            );

            CREATE TABLE procurement.SupplierReturnTerms
            (
                SupplierReturnTermId uniqueidentifier NOT NULL CONSTRAINT PK_ProcurementCheck_SupplierReturnTerms PRIMARY KEY,
                Version int NOT NULL,
                ReturnWindowDays int NULL,
                EffectiveFromUtc datetime2(3) NOT NULL,
                EffectiveToUtc datetime2(3) NULL,
                CONSTRAINT CK_SupplierReturnTerms_Version_Positive CHECK (Version > 0),
                CONSTRAINT CK_SupplierReturnTerms_ReturnWindowDays_NonNegative CHECK (ReturnWindowDays IS NULL OR ReturnWindowDays >= 0),
                CONSTRAINT CK_SupplierReturnTerms_EffectivePeriod_Valid CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
            );
            """);

        // NULL في CurrentRevisionNumber صالح أثناء Draft؛ أصغر مبلغ موجب صالح هو 0.001.
        await database.ExecuteAsync("""
            INSERT INTO procurement.SupplierPayments (SupplierPaymentId, PaymentAmount)
            VALUES ('a4400000-0000-0000-0000-000000000001', 0.001);

            INSERT INTO procurement.SupplierPaymentAllocations (SupplierPaymentAllocationId, AllocatedAmount)
            VALUES ('a4400000-0000-0000-0000-000000000002', 0.001);

            INSERT INTO procurement.PurchaseOrders (PurchaseOrderId, CurrentRevisionNumber)
            VALUES
                ('a4400000-0000-0000-0000-000000000003', NULL),
                ('a4400000-0000-0000-0000-000000000004', 1);

            INSERT INTO procurement.PurchaseOrderRevisions
                (PurchaseOrderRevisionId, RevisionNumber, SnapshotPayload)
            VALUES
                ('a4400000-0000-0000-0000-000000000005', 1, N'{"schemaVersion":1,"purchaseOrder":{},"lines":[]}');

            INSERT INTO procurement.Suppliers
                (SupplierId, SupplierStatus, SuspensionReason, ApprovedAtUtc, ApprovedByUserId, SuspendedAtUtc, SuspendedByUserId)
            VALUES
                ('a4400000-0000-0000-0000-000000000006', 1, NULL, NULL, NULL, NULL, NULL),
                ('a4400000-0000-0000-0000-000000000007', 3, N'Contract suspended', '2026-12-01T10:00:00', 'a4400000-0000-0000-0000-000000000099', '2026-12-02T10:00:00', 'a4400000-0000-0000-0000-000000000099');

            INSERT INTO procurement.SupplierReturnTerms
                (SupplierReturnTermId, Version, ReturnWindowDays, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('a4400000-0000-0000-0000-000000000008', 1, NULL, '2026-01-01', NULL),
                ('a4400000-0000-0000-0000-000000000009', 2, 0, '2026-01-01', '2027-01-01');
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPayments (SupplierPaymentId, PaymentAmount)
            VALUES ('a4400000-0000-0000-0000-000000000011', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPayments (SupplierPaymentId, PaymentAmount)
            VALUES ('a4400000-0000-0000-0000-000000000012', -0.001);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPaymentAllocations (SupplierPaymentAllocationId, AllocatedAmount)
            VALUES ('a4400000-0000-0000-0000-000000000013', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPaymentAllocations (SupplierPaymentAllocationId, AllocatedAmount)
            VALUES ('a4400000-0000-0000-0000-000000000014', -0.001);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrders (PurchaseOrderId, CurrentRevisionNumber)
            VALUES ('a4400000-0000-0000-0000-000000000015', 0);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrders (PurchaseOrderId, CurrentRevisionNumber)
            VALUES ('a4400000-0000-0000-0000-000000000016', -1);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrderRevisions
                (PurchaseOrderRevisionId, RevisionNumber, SnapshotPayload)
            VALUES ('a4400000-0000-0000-0000-000000000017', 0, N'{"schemaVersion":1,"purchaseOrder":{},"lines":[]}');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.PurchaseOrderRevisions
                (PurchaseOrderRevisionId, RevisionNumber, SnapshotPayload)
            VALUES ('a4400000-0000-0000-0000-000000000018', 1, N'[]');
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.Suppliers (SupplierId, SupplierStatus, SuspensionReason)
            VALUES ('a4400000-0000-0000-0000-000000000021', 3, NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.Suppliers (SupplierId, SupplierStatus, ApprovedAtUtc, ApprovedByUserId)
            VALUES ('a4400000-0000-0000-0000-000000000022', 1, '2026-12-01T10:00:00', NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.Suppliers (SupplierId, SupplierStatus, SuspendedAtUtc, SuspendedByUserId)
            VALUES ('a4400000-0000-0000-0000-000000000023', 1, '2026-12-01T10:00:00', NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, Version, EffectiveFromUtc)
            VALUES ('a4400000-0000-0000-0000-000000000024', 0, '2026-01-01');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, Version, ReturnWindowDays, EffectiveFromUtc)
            VALUES ('a4400000-0000-0000-0000-000000000025', 1, -1, '2026-01-01');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierReturnTerms (SupplierReturnTermId, Version, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('a4400000-0000-0000-0000-000000000026', 1, '2026-02-01', '2026-01-01');
            """);

        var constraints = await database.QueryAsync("""
            SELECT name, is_disabled, is_not_trusted
            FROM sys.check_constraints
            WHERE parent_object_id IN
            (
                OBJECT_ID(N'procurement.SupplierPayments'),
                OBJECT_ID(N'procurement.SupplierPaymentAllocations'),
                OBJECT_ID(N'procurement.PurchaseOrders'),
                OBJECT_ID(N'procurement.PurchaseOrderRevisions'),
                OBJECT_ID(N'procurement.Suppliers'),
                OBJECT_ID(N'procurement.SupplierReturnTerms')
            )
            ORDER BY name;
            """);

        var expectedNames = new[]
        {
            "CK_PurchaseOrderRevisions_RevisionNumber_Positive",
            "CK_PurchaseOrderRevisions_SnapshotPayload_Json",
            "CK_PurchaseOrders_CurrentRevisionNumber_Valid",
            "CK_SupplierPaymentAllocations_AllocatedAmount_Positive",
            "CK_SupplierPayments_PaymentAmount_Positive",
            "CK_Suppliers_SuspensionReason_Required",
            "CK_Suppliers_ApprovalActorTimestamp_Paired",
            "CK_Suppliers_SuspensionActorTimestamp_Paired",
            "CK_SupplierReturnTerms_Version_Positive",
            "CK_SupplierReturnTerms_ReturnWindowDays_NonNegative",
            "CK_SupplierReturnTerms_EffectivePeriod_Valid"
        };

        Assert.Equal(expectedNames.OrderBy(name => name, StringComparer.Ordinal), constraints.Select(row => Assert.IsType<string>(row["name"])).OrderBy(name => name, StringComparer.Ordinal));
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
