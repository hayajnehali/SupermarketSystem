using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يختبر قيود الأكواد الرقمية للمشتريات على SQL Server 2025 ويتحقق من قبول القيم المعتمدة ورفض غيرها.
/// SQL Server 2025 contracts for the Procurement numeric-code CHECK catalogue in TD-32C.
/// Shared Branch/Central projections are tested independently. This isolated contract DDL
/// is not evidence that a production database has been deployed.
/// </summary>
public sealed class ProcurementNumericCodeCheckContractTests
{
    [Fact]
    public async Task Procurement_Numeric_Code_Checks_Accept_Only_Approved_Codes_And_Are_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("ProcurementNumericCodes");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync("CREATE SCHEMA procurement_Branch;");
        await database.ExecuteAsync("CREATE SCHEMA procurement_Central;");

        var cases = new[]
        {
            new CheckCase("Suppliers", "SupplierStatus", "CK_Suppliers_SupplierStatus_Code", new[] { 1, 2, 3 }, "Central"),
            new CheckCase("SupplierReturnTerms", "TransportCostResponsibility", "CK_SupplierReturnTerms_TransportCostResponsibility_Code", new[] { 1, 2, 3 }, "Central") { AllowsNull = true },
            new CheckCase("SupplierReturnTerms", "CompensationMethod", "CK_SupplierReturnTerms_CompensationMethod_Code", new[] { 1, 2, 3, 4 }, "Central") { AllowsNull = true },
            new CheckCase("PurchaseRequests", "RequestStatus", "CK_PurchaseRequests_RequestStatus_Code", new[] { 1, 2, 3, 4, 5 }, "Branch", "Central"),
            new CheckCase("PurchaseRequestDecisions", "Decision", "CK_PurchaseRequestDecisions_Decision_Code", new[] { 1, 2, 3 }, "Central"),
            new CheckCase("PurchaseRequestDecisionLines", "LineDecision", "CK_PurchaseRequestDecisionLines_LineDecision_Code", new[] { 1, 2, 3 }, "Central"),
            new CheckCase("PurchaseOrders", "PurchaseOrderStatus", "CK_PurchaseOrders_PurchaseOrderStatus_Code", new[] { 1, 2, 3, 4, 5 }, "Central"),
            new CheckCase("PurchaseReceipts", "ReceiptStatus", "CK_PurchaseReceipts_ReceiptStatus_Code", new[] { 1, 2, 3, 4, 5 }, "Branch", "Central"),
            new CheckCase("PurchaseReceiptDecisions", "Decision", "CK_PurchaseReceiptDecisions_Decision_Code", new[] { 1, 2, 3 }, "Central"),
            new CheckCase("PurchaseReceiptDecisions", "DecisionType", "CK_PurchaseReceiptDecisions_DecisionType_Code", new[] { 1, 2, 3 }, "Central"),
            new CheckCase("PurchaseReceiptDecisionLines", "Decision", "CK_PurchaseReceiptDecisionLines_Decision_Code", new[] { 1, 2 }, "Central"),
            new CheckCase("SupplierInvoices", "InvoiceStatus", "CK_SupplierInvoices_InvoiceStatus_Code", new[] { 1, 2, 3, 4, 5 }, "Branch", "Central"),
            new CheckCase("SupplierInvoiceMatchLines", "MatchStatus", "CK_SupplierInvoiceMatchLines_MatchStatus_Code", new[] { 1, 2, 3, 4 }, "Central"),
            new CheckCase("SupplierInvoiceDiscrepancies", "DiscrepancyType", "CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code", new[] { 1, 2, 3, 4 }, "Central"),
            new CheckCase("SupplierInvoiceDiscrepancies", "ResolutionStatus", "CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code", new[] { 1, 2, 3, 4 }, "Central"),
            new CheckCase("SupplierPayments", "PaymentMethod", "CK_SupplierPayments_PaymentMethod_Code", new[] { 1, 2, 3, 4, 5 }, "Central"),
            new CheckCase("SupplierPayments", "PaymentStatus", "CK_SupplierPayments_PaymentStatus_Code", new[] { 1, 2, 3, 4, 5 }, "Central"),
            new CheckCase("SupplierReturns", "ReturnStatus", "CK_SupplierReturns_ReturnStatus_Code", new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, "Branch", "Central"),
            new CheckCase("SupplierReturnLines", "ReturnReason", "CK_SupplierReturnLines_ReturnReason_Code", new[] { 1, 2, 3, 4, 5, 6, 7 }, "Branch", "Central"),
            new CheckCase("SupplierReturnEvents", "EventType", "CK_SupplierReturnEvents_EventType_Code", new[] { 1, 2, 3, 4 }, "Branch", "Central"),
            new CheckCase("SupplierReturnSettlements", "CompensationMethod", "CK_SupplierReturnSettlements_CompensationMethod_Code", new[] { 1, 2, 3, 4 }, "Central"),
            new CheckCase("SupplierReturnSettlements", "SettlementStatus", "CK_SupplierReturnSettlements_SettlementStatus_Code", new[] { 1, 2, 3 }, "Central")
        };

        var created = new List<(string schemaName, string tableName, CheckCase check)>();
        var ordinal = 0;
        foreach (var check in cases)
        {
            foreach (var owner in check.Owners)
            {
                var schemaName = $"procurement_{owner}";
                var tableName = $"{owner}_{check.TableName}_{ordinal++}";
                var allowedCodes = string.Join(", ", check.AllowedCodes);
                var columnNullability = check.AllowsNull ? "NULL" : "NOT NULL";
                var predicate = check.AllowsNull
                    ? $"([{check.ColumnName}] IS NULL OR [{check.ColumnName}] IN ({allowedCodes}))"
                    : $"[{check.ColumnName}] IN ({allowedCodes})";
                await database.ExecuteAsync($"""
                    CREATE TABLE [{schemaName}].[{tableName}]
                    (
                        Id uniqueidentifier NOT NULL CONSTRAINT [PK_{tableName}] PRIMARY KEY,
                        [{check.ColumnName}] tinyint {columnNullability},
                        CONSTRAINT [{check.ConstraintName}] CHECK ({predicate})
                    );
                    """);
                created.Add((schemaName, tableName, check));
            }
        }

        foreach (var item in created)
        {
            foreach (var allowedCode in item.check.AllowedCodes)
            {
                await database.ExecuteAsync($"""
                    INSERT INTO [{item.schemaName}].[{item.tableName}] (Id, [{item.check.ColumnName}])
                    VALUES ('{Guid.NewGuid()}', {allowedCode});
                    """);
            }

            if (item.check.AllowsNull)
            {
                await database.ExecuteAsync($"""
                    INSERT INTO [{item.schemaName}].[{item.tableName}] (Id, [{item.check.ColumnName}])
                    VALUES ('${Guid.NewGuid()}', NULL);
                    """);
            }

            foreach (var invalidCode in new[] { 0, item.check.AllowedCodes.Max() + 1, 255 })
            {
                var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync($"""
                    INSERT INTO [{item.schemaName}].[{item.tableName}] (Id, [{item.check.ColumnName}])
                    VALUES ('{Guid.NewGuid()}', {invalidCode});
                    """));
                Assert.Equal(547, exception.Number);
            }

            var metadata = await database.QueryAsync($"""
                SELECT cc.name AS ConstraintName,
                       cc.is_disabled AS IsDisabled,
                       cc.is_not_trusted AS IsNotTrusted,
                       OBJECT_NAME(cc.parent_object_id) AS TableName
                FROM sys.check_constraints AS cc
                WHERE cc.name = N'{item.check.ConstraintName}'
                  AND cc.parent_object_id = OBJECT_ID(N'[{item.schemaName}].[{item.tableName}]');
                """);
            var constraint = Assert.Single(metadata);
            Assert.Equal(item.check.ConstraintName, constraint["ConstraintName"]?.ToString());
            Assert.Equal(item.tableName, constraint["TableName"]?.ToString());
            Assert.Equal(false, constraint["IsDisabled"]);
            Assert.Equal(false, constraint["IsNotTrusted"]);
        }
    }

    private sealed record CheckCase(
        string TableName,
        string ColumnName,
        string ConstraintName,
        int[] AllowedCodes,
        params string[] Owners)
    {
        public bool AllowsNull { get; init; }
    }
}
