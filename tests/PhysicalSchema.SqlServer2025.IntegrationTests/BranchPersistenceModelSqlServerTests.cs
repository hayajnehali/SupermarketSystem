using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Operations;
using Branch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Time;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من أن نموذج EF للفرع ينشئ قيود المستودعات والمخزون المعتمدة.
/// </summary>
public sealed class BranchPersistenceModelSqlServerTests
{
    [Fact]
    public async Task Branch_Purchase_Request_Tables_Should_Use_Approved_Constraints_And_Keys()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPurchaseRequestModel");
        var options = new DbContextOptionsBuilder<BranchDbContext>().UseSqlServer(database.ConnectionString).Options;
        await using var context = new BranchDbContext(options, new FixedClock(new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.Zero)));
        await context.Database.EnsureCreatedAsync();

        var checks = await database.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE name IN " +
            "('CK_PurchaseRequests_RequestStatus_Code', 'CK_PurchaseRequestLines_RequestedQuantity_Positive')");
        Assert.Equal(2, checks.Count);

        var keys = await database.QueryAsync(
            "SELECT name AS Name FROM sys.key_constraints WHERE name IN " +
            "('PK_PurchaseRequests', 'PK_PurchaseRequestLines', 'AK_PurchaseRequestLines_Request_Line')");
        Assert.Equal(3, keys.Count);

        var foreignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name FROM sys.foreign_keys AS fk " +
            "JOIN sys.tables AS t ON t.object_id = fk.parent_object_id " +
            "WHERE t.name IN ('PurchaseRequestLines') AND fk.delete_referential_action_desc <> 'NO_ACTION'");
        Assert.Empty(foreignKeys);
        var requestLineForeignKeys = await database.QueryAsync(
            "SELECT fk.name AS Name FROM sys.foreign_keys AS fk " +
            "JOIN sys.tables AS t ON t.object_id = fk.parent_object_id " +
            "WHERE t.name = 'PurchaseRequestLines'");
        Assert.Equal(3, requestLineForeignKeys.Count);
    }

    [Fact]
    public async Task Expense_Request_Document_And_Execution_Should_Roundtrip()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchExpenseModel");
        var now = new DateTimeOffset(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);
        var options = new DbContextOptionsBuilder<BranchDbContext>().UseSqlServer(database.ConnectionString).Options;
        await using var context = new BranchDbContext(options, new FixedClock(now));
        await context.Database.EnsureCreatedAsync();
        var request = ExpenseRequest.Submit(Guid.NewGuid(), "EXP-001", 1, Guid.NewGuid(), Guid.NewGuid(), 15m, "Supplies", Guid.NewGuid(), now.UtcDateTime);
        var hash = new byte[32];
        request.AddDocument(ExpenseDocumentStage.Quotation, "expenses/quote", "quote.pdf", "application/pdf", Guid.NewGuid(), now.UtcDateTime, hash, 42);
        request.ApplyCentralDecision(true);
        var execution = request.Execute(Guid.NewGuid(), 15m, 15m, "JOD", Guid.NewGuid(), now.UtcDateTime, Guid.NewGuid());
        context.ExpenseRequests.Add(request);
        context.ExpenseExecutions.Add(execution);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var stored = await context.ExpenseRequests.Include(x => x.Documents).SingleAsync(x => x.Id == request.Id);
        Assert.Equal(ExpenseRequestStatus.Executed, stored.Status);
        Assert.Equal(hash, Assert.Single(stored.Documents).DocumentHash);
        Assert.Equal(15m, (await context.ExpenseExecutions.SingleAsync(x => x.Id == execution.Id)).ActualAmount);
    }

    [Fact]
    public async Task BranchDbContext_Should_Create_Approved_Warehouse_And_Inventory_Model()
    {
        await using var testDatabase = await SqlServer2025TestDatabase.CreateAsync("BranchPhase9Model");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.Zero));
        var options = new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(testDatabase.ConnectionString)
            .Options;

        await using var context = new BranchDbContext(options, clock);
        await context.Database.EnsureCreatedAsync();

        var checkConstraints = await testDatabase.QueryAsync(
            "SELECT name AS Name FROM sys.check_constraints WHERE name IN (" +
            "'CK_WarehouseLocations_LocationType_Code', " +
            "'CK_InventoryBalances_QuantityBuckets_NonNegative', " +
            "'CK_InventoryBalances_UnavailableBuckets_WithinOnHand', " +
            "'CK_InventoryBatches_OriginalQuantity_Positive', " +
            "'CK_InventoryBatches_UnitCost_NonNegative', " +
            "'CK_InventoryBatches_BatchStatus_Code', " +
            "'CK_InventoryMovements_MovementType_Code', " +
            "'CK_InventoryMovementLines_Quantity_Positive', " +
            "'CK_PurchaseReceipts_ReceiptStatus_Code', " +
            "'CK_PurchaseReceipts_ExceptionalReason_Required', " +
            "'CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission', " +
            "'CK_PurchaseReceipts_ApprovalId_OnlyForExceptional', " +
            "'CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired', " +
            "'CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted', " +
            "'CK_PurchaseReceiptLines_ReceivedQuantity_Positive', " +
            "'CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative', " +
            "'CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived', " +
            "'CK_PurchaseReceiptLines_ExcessQuantity_NonNegative', " +
            "'CK_PurchaseReceiptLines_UnitCost_NonNegative')");

        Assert.Equal(19, checkConstraints.Count);

        var receiptLineCompositeForeignKey = await testDatabase.QueryAsync(
            "SELECT fk.name AS Name FROM sys.foreign_keys AS fk " +
            "JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id " +
            "WHERE fk.parent_object_id = OBJECT_ID('inventory.InventoryBatches') " +
            "AND fk.referenced_object_id = OBJECT_ID('procurement.PurchaseReceiptLines') " +
            "GROUP BY fk.name HAVING COUNT(*) = 3");
        Assert.Single(receiptLineCompositeForeignKey);

        var foreignKeys = await testDatabase.QueryAsync(
            "SELECT name AS Name FROM sys.foreign_keys " +
            "WHERE delete_referential_action_desc <> 'NO_ACTION'");
        Assert.Empty(foreignKeys);

        var warehouse = Warehouse.Create("PHASE9", "Phase 9 test warehouse", isDefault: true);
        context.Warehouses.Add(warehouse);
        await context.SaveChangesAsync();

        var createdAtRows = await testDatabase.QueryAsync(
            "SELECT CreatedAtUtc AS CreatedAtUtc FROM inventory.Warehouses " +
            "WHERE WarehouseId = '" + warehouse.Id + "'");
        Assert.Single(createdAtRows);
        Assert.Equal(clock.UtcNow.UtcDateTime, createdAtRows[0]["CreatedAtUtc"]);
    }

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لاختبار قيمة CreatedAtUtc التي يسجلها DbContext.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
