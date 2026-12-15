using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لبقية قيود CHECK الصفّية للمشتريات والفواتير والموردين في TD-32C.
/// تُختبر النسخ المتزامنة في Branch وCentral بصورة مستقلة، دون الادعاء بنشر مخطط الإنتاج.
/// SQL Server 2025 contracts for remaining Procurement row-local CHECK predicates.
/// </summary>
public sealed class ProcurementRemainingRowCheckContractTests
{
    [Fact]
    public async Task Order_And_Invoice_Row_Local_Checks_Enforce_Exact_Boundaries()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcurementOrderInvoiceChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA procurement_Central;");
        await database.ExecuteAsync("CREATE SCHEMA procurement_Branch;");

        foreach (var owner in new[] { "Central", "Branch" })
        {
            var schema = $"procurement_{owner}";
            if (owner == "Central")
            {
                await ExecuteCreateStatementsAsync(database, $"""
                    CREATE TABLE [{schema}].PurchaseOrderLines
                    (
                        Id uniqueidentifier NOT NULL PRIMARY KEY,
                        OrderedQuantity decimal(18,3) NOT NULL,
                        UnitPurchasePrice decimal(18,3) NOT NULL,
                        LineTotal decimal(18,3) NOT NULL,
                        CONSTRAINT CK_PurchaseOrderLines_OrderedQuantity_Positive CHECK (OrderedQuantity > 0),
                        CONSTRAINT CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative CHECK (UnitPurchasePrice >= 0),
                        CONSTRAINT CK_PurchaseOrderLines_LineTotal_NonNegative CHECK (LineTotal >= 0)
                    );
                    CREATE TABLE [{schema}].PurchaseOrders
                    (
                        Id uniqueidentifier NOT NULL PRIMARY KEY,
                        ApprovedByUserId uniqueidentifier NULL,
                        ApprovedAtUtc datetime2(3) NULL,
                        CONSTRAINT CK_PurchaseOrders_ApprovalActorTimestamp_Paired
                            CHECK ((ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR
                                   (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL))
                    );
                    CREATE TABLE [{schema}].SupplierInvoiceDueDates
                    (
                        Id uniqueidentifier NOT NULL PRIMARY KEY,
                        DueAmount decimal(18,3) NOT NULL,
                        CONSTRAINT CK_SupplierInvoiceDueDates_DueAmount_Positive CHECK (DueAmount > 0)
                    );
                    CREATE TABLE [{schema}].SupplierInvoiceMatchLines
                    (
                        Id uniqueidentifier NOT NULL PRIMARY KEY,
                        PurchaseOrderLineId uniqueidentifier NULL,
                        MatchedQuantity decimal(18,3) NOT NULL,
                        MatchedUnitPrice decimal(18,3) NOT NULL,
                        CONSTRAINT CK_SupplierInvoiceMatchLines_POReceiptLine_Required CHECK (PurchaseOrderLineId IS NOT NULL),
                        CONSTRAINT CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive CHECK (MatchedQuantity > 0),
                        CONSTRAINT CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative CHECK (MatchedUnitPrice >= 0)
                    );
                    CREATE TABLE [{schema}].SupplierInvoiceDiscrepancies
                    (
                        Id uniqueidentifier NOT NULL PRIMARY KEY,
                        ResolutionStatus tinyint NOT NULL,
                        ResolvedByUserId uniqueidentifier NULL,
                        ResolvedAtUtc datetime2(3) NULL,
                        ResolutionReason nvarchar(500) NULL,
                        CONSTRAINT CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired
                            CHECK ((ResolutionStatus = 1 AND ResolvedByUserId IS NULL AND ResolvedAtUtc IS NULL AND ResolutionReason IS NULL)
                                OR (ResolutionStatus IN (2,3,4) AND ResolvedByUserId IS NOT NULL AND ResolvedAtUtc IS NOT NULL
                                    AND NULLIF(LTRIM(RTRIM(ResolutionReason)), N'') IS NOT NULL))
                    );
                    """);
            }

            await ExecuteCreateStatementsAsync(database, $"""
                CREATE TABLE [{schema}].PurchaseRequestLines
                (
                    Id uniqueidentifier NOT NULL PRIMARY KEY,
                    RequestedQuantity decimal(18,3) NOT NULL,
                    CONSTRAINT CK_PurchaseRequestLines_RequestedQuantity_Positive CHECK (RequestedQuantity > 0)
                );
                CREATE TABLE [{schema}].SupplierInvoiceLines
                (
                    Id uniqueidentifier NOT NULL PRIMARY KEY,
                    InvoicedQuantity decimal(18,3) NOT NULL,
                    UnitPrice decimal(18,3) NOT NULL,
                    LineAmount decimal(18,3) NOT NULL,
                    CONSTRAINT CK_SupplierInvoiceLines_InvoicedQuantity_Positive CHECK (InvoicedQuantity > 0),
                    CONSTRAINT CK_SupplierInvoiceLines_UnitPrice_NonNegative CHECK (UnitPrice >= 0),
                    CONSTRAINT CK_SupplierInvoiceLines_LineAmount_NonNegative CHECK (LineAmount >= 0)
                );
                CREATE TABLE [{schema}].SupplierInvoices
                (
                    Id uniqueidentifier NOT NULL PRIMARY KEY,
                    InvoiceStatus tinyint NOT NULL,
                    Subtotal decimal(18,3) NOT NULL,
                    TotalAmount decimal(18,3) NOT NULL,
                    ApprovedByUserId uniqueidentifier NULL,
                    ApprovedAtUtc datetime2(3) NULL,
                    CONSTRAINT CK_SupplierInvoices_Subtotal_NonNegative CHECK (Subtotal >= 0),
                    CONSTRAINT CK_SupplierInvoices_TotalAmount_Positive CHECK (TotalAmount > 0),
                    CONSTRAINT CK_SupplierInvoices_ApprovalActorTimestamp_Paired
                        CHECK ((ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR
                               (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL))
                );
                """);

            await database.ExecuteAsync($"""
                INSERT INTO [{schema}].PurchaseRequestLines VALUES ('a4610000-0000-0000-0000-000000000001', 0.001);
                INSERT INTO [{schema}].SupplierInvoiceLines VALUES ('a4610000-0000-0000-0000-000000000002', 0.001, 0, 0);
                INSERT INTO [{schema}].SupplierInvoices VALUES ('a4610000-0000-0000-0000-000000000003', 1, 0, 0.001, NULL, NULL);
                """);
            await AssertCheckViolationAsync(database, $"""
                INSERT INTO [{schema}].PurchaseRequestLines VALUES ('a4610000-0000-0000-0000-000000000011', 0);
                """);
            await AssertCheckViolationAsync(database, $"""
                INSERT INTO [{schema}].SupplierInvoiceLines VALUES ('a4610000-0000-0000-0000-000000000012', 0, 0, 0);
                """);
            await AssertCheckViolationAsync(database, $"""
                INSERT INTO [{schema}].SupplierInvoiceLines VALUES ('a4610000-0000-0000-0000-000000000013', 1, -0.001, 0);
                """);
            await AssertCheckViolationAsync(database, $"""
                INSERT INTO [{schema}].SupplierInvoiceLines VALUES ('a4610000-0000-0000-0000-000000000014', 1, 0, -0.001);
                """);
            await AssertCheckViolationAsync(database, $"""
                INSERT INTO [{schema}].SupplierInvoices VALUES ('a4610000-0000-0000-0000-000000000015', 1, 0, 0, NULL, NULL);
                """);

            if (owner == "Central")
            {
                await database.ExecuteAsync($"""
                    INSERT INTO [{schema}].PurchaseOrderLines VALUES ('a4610000-0000-0000-0000-000000000004', 0.001, 0, 0);
                    INSERT INTO [{schema}].PurchaseOrders VALUES ('a4610000-0000-0000-0000-000000000005', NULL, NULL);
                    INSERT INTO [{schema}].SupplierInvoiceDueDates VALUES ('a4610000-0000-0000-0000-000000000006', 0.001);
                    INSERT INTO [{schema}].SupplierInvoiceMatchLines VALUES
                        ('a4610000-0000-0000-0000-000000000007', 'a4610000-0000-0000-0000-000000000008', 0.001, 0);
                    INSERT INTO [{schema}].SupplierInvoiceDiscrepancies VALUES
                        ('a4610000-0000-0000-0000-000000000009', 1, NULL, NULL, NULL);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].PurchaseOrderLines VALUES ('a4610000-0000-0000-0000-000000000021', 0, 0, 0);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].PurchaseOrderLines VALUES ('a4610000-0000-0000-0000-000000000022', 1, -0.001, 0);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].PurchaseOrderLines VALUES ('a4610000-0000-0000-0000-000000000023', 1, 0, -0.001);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].PurchaseOrders VALUES ('a4610000-0000-0000-0000-000000000024', NULL, '2026-12-15T10:00:00');
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceDueDates VALUES ('a4610000-0000-0000-0000-000000000025', 0);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceMatchLines VALUES ('a4610000-0000-0000-0000-000000000026', NULL, 1, 0);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceMatchLines VALUES ('a4610000-0000-0000-0000-000000000027', 'a4610000-0000-0000-0000-000000000008', 0, 0);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceMatchLines VALUES ('a4610000-0000-0000-0000-000000000028', 'a4610000-0000-0000-0000-000000000008', 1, -0.001);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceDiscrepancies VALUES ('a4610000-0000-0000-0000-000000000029', 1, 'a4610000-0000-0000-0000-000000000030', NULL, N'Invalid open resolution');
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoiceDiscrepancies VALUES ('a4610000-0000-0000-0000-000000000031', 2, NULL, NULL, NULL);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoices VALUES ('a4610000-0000-0000-0000-000000000032', 1, 0, 1, 'a4610000-0000-0000-0000-000000000033', NULL);
                    """);
                await AssertCheckViolationAsync(database, $"""
                    INSERT INTO [{schema}].SupplierInvoices VALUES ('a4610000-0000-0000-0000-000000000034', 1, -0.001, 1, NULL, NULL);
                    """);
            }
        }

        var expected = new[]
        {
            "CK_PurchaseOrderLines_OrderedQuantity_Positive",
            "CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative",
            "CK_PurchaseOrderLines_LineTotal_NonNegative",
            "CK_PurchaseOrders_ApprovalActorTimestamp_Paired",
            "CK_PurchaseRequestLines_RequestedQuantity_Positive",
            "CK_SupplierInvoiceDueDates_DueAmount_Positive",
            "CK_SupplierInvoiceLines_InvoicedQuantity_Positive",
            "CK_SupplierInvoiceLines_UnitPrice_NonNegative",
            "CK_SupplierInvoiceLines_LineAmount_NonNegative",
            "CK_SupplierInvoiceMatchLines_POReceiptLine_Required",
            "CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive",
            "CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative",
            "CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired",
            "CK_SupplierInvoices_Subtotal_NonNegative",
            "CK_SupplierInvoices_TotalAmount_Positive",
            "CK_SupplierInvoices_ApprovalActorTimestamp_Paired"
        };
        var metadata = await database.QueryAsync("""
            SELECT name, is_disabled, is_not_trusted
            FROM sys.check_constraints
            WHERE name IN (
                'CK_PurchaseOrderLines_OrderedQuantity_Positive',
                'CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative',
                'CK_PurchaseOrderLines_LineTotal_NonNegative',
                'CK_PurchaseOrders_ApprovalActorTimestamp_Paired',
                'CK_PurchaseRequestLines_RequestedQuantity_Positive',
                'CK_SupplierInvoiceDueDates_DueAmount_Positive',
                'CK_SupplierInvoiceLines_InvoicedQuantity_Positive',
                'CK_SupplierInvoiceLines_UnitPrice_NonNegative',
                'CK_SupplierInvoiceLines_LineAmount_NonNegative',
                'CK_SupplierInvoiceMatchLines_POReceiptLine_Required',
                'CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive',
                'CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative',
                'CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired',
                'CK_SupplierInvoices_Subtotal_NonNegative',
                'CK_SupplierInvoices_TotalAmount_Positive',
                'CK_SupplierInvoices_ApprovalActorTimestamp_Paired'
            );
            """);
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal),
            metadata.Select(row => Assert.IsType<string>(row["name"])).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(metadata, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });
    }


    [Fact]
    public async Task Supplier_Master_Conditional_Checks_Enforce_Approved_Values()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcurementSupplierMasterChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA procurement;");

        await ExecuteCreateStatementsAsync(database, """
            CREATE TABLE procurement.SupplierPayments
            (
                Id uniqueidentifier NOT NULL PRIMARY KEY,
                PaymentMethod tinyint NOT NULL,
                ExternalReference nvarchar(500) NULL,
                CONSTRAINT CK_SupplierPayments_OtherApproved_ExternalReference_Required
                    CHECK (PaymentMethod <> 5 OR
                        NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ExternalReference,
                            N' ', N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), NCHAR(160), N''), N'') IS NOT NULL)
            );
            CREATE TABLE procurement.SupplierProductIdentifiers
            (
                Id uniqueidentifier NOT NULL PRIMARY KEY,
                SupplierProductCode nvarchar(80) NULL,
                SupplierBarcode nvarchar(64) NULL,
                CONSTRAINT CK_SupplierProductIdentifiers_AtLeastOneIdentifier
                    CHECK (NULLIF(SupplierProductCode, N'') IS NOT NULL OR NULLIF(SupplierBarcode, N'') IS NOT NULL)
            );
            CREATE TABLE procurement.SupplierProductPrices
            (
                Id uniqueidentifier NOT NULL PRIMARY KEY,
                UnitPurchasePrice decimal(18,3) NOT NULL,
                EffectiveFromUtc datetime2(3) NOT NULL,
                EffectiveToUtc datetime2(3) NULL,
                CONSTRAINT CK_SupplierProductPrices_UnitPurchasePrice_NonNegative CHECK (UnitPurchasePrice >= 0),
                CONSTRAINT CK_SupplierProductPrices_EffectivePeriod_Valid
                    CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
            );
            CREATE TABLE procurement.SupplierProductTerms
            (
                Id uniqueidentifier NOT NULL PRIMARY KEY,
                EffectiveFromUtc datetime2(3) NOT NULL,
                EffectiveToUtc datetime2(3) NULL,
                CONSTRAINT CK_SupplierProductTerms_EffectivePeriod_Valid
                    CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
            );

            INSERT INTO procurement.SupplierPayments VALUES
                ('a4620000-0000-0000-0000-000000000001', 1, NULL),
                ('a4620000-0000-0000-0000-000000000002', 5, N'BANK-REF-001');
            INSERT INTO procurement.SupplierProductIdentifiers VALUES
                ('a4620000-0000-0000-0000-000000000003', N'SUP-001', NULL),
                ('a4620000-0000-0000-0000-000000000004', NULL, N'123456789');
            INSERT INTO procurement.SupplierProductPrices VALUES
                ('a4620000-0000-0000-0000-000000000005', 0, '2026-01-01', NULL);
            INSERT INTO procurement.SupplierProductTerms VALUES
                ('a4620000-0000-0000-0000-000000000006', '2026-01-01', NULL);
            """);

        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPayments VALUES
                ('a4620000-0000-0000-0000-000000000011', 5, NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierPayments VALUES
                ('a4620000-0000-0000-0000-000000000012', 5, N' ' + NCHAR(9) + NCHAR(10) + NCHAR(13) + NCHAR(160));
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductIdentifiers VALUES
                ('a4620000-0000-0000-0000-000000000013', NULL, NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductIdentifiers VALUES
                ('a4620000-0000-0000-0000-000000000014', N'', N'');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductPrices VALUES
                ('a4620000-0000-0000-0000-000000000015', -0.001, '2026-01-01', NULL);
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductPrices VALUES
                ('a4620000-0000-0000-0000-000000000016', 0, '2026-02-01', '2026-02-01');
            """);
        await AssertCheckViolationAsync(database, """
            INSERT INTO procurement.SupplierProductTerms VALUES
                ('a4620000-0000-0000-0000-000000000017', '2026-02-01', '2026-01-31');
            """);

        var expected = new[]
        {
            "CK_SupplierPayments_OtherApproved_ExternalReference_Required",
            "CK_SupplierProductIdentifiers_AtLeastOneIdentifier",
            "CK_SupplierProductPrices_UnitPurchasePrice_NonNegative",
            "CK_SupplierProductPrices_EffectivePeriod_Valid",
            "CK_SupplierProductTerms_EffectivePeriod_Valid"
        };
        var metadata = await database.QueryAsync("""
            SELECT name, is_disabled, is_not_trusted
            FROM sys.check_constraints
            WHERE parent_object_id IN
            (
                OBJECT_ID(N'procurement.SupplierPayments'),
                OBJECT_ID(N'procurement.SupplierProductIdentifiers'),
                OBJECT_ID(N'procurement.SupplierProductPrices'),
                OBJECT_ID(N'procurement.SupplierProductTerms')
            );
            """);
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal),
            metadata.Select(row => Assert.IsType<string>(row["name"])).OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(metadata, row =>
        {
            Assert.Equal(false, row["is_disabled"]);
            Assert.Equal(false, row["is_not_trusted"]);
        });
    }


    private static async Task ExecuteCreateStatementsAsync(SqlServer2025TestDatabase database, string sql)
    {
        // SQL Server integration fixtures execute each CREATE TABLE as its own batch.
        // This keeps DDL batch boundaries explicit and avoids parser state leaking
        // between consecutive CREATE TABLE statements in a single command.
        foreach (var statement in Regex.Split(sql, @"(?=CREATE TABLE\s)", RegexOptions.IgnoreCase)
                     .Where(statement => !string.IsNullOrWhiteSpace(statement)))
        {
            await database.ExecuteAsync(statement);
        }
    }

    private static async Task AssertCheckViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }
}
