using Branch.Domain.Pos.Fulfillment;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.Pos.Fulfillment.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يتحقق على SQL Server 2025 من عقود تنفيذ التجهيز المحلي في الفرع.
/// </summary>
public sealed class BranchFulfillmentSqlServerTests
{
    private static readonly string[] Tables =
    [
        "fulfillment.FulfillmentTasks",
        "fulfillment.FulfillmentExceptions",
        "fulfillment.PickingSessions",
        "fulfillment.PickingLines",
        "fulfillment.PickingLineScans",
        "fulfillment.DeliveryAssignments",
        "fulfillment.DeliveryAttempts",
        "fulfillment.PickupHandovers",
        "fulfillment.FailedDeliveryReturns",
        "fulfillment.FailedDeliveryReturnLines",
        "fulfillment.DeliveryReturnInspections"
    ];

    private static readonly Dictionary<string, string> PrimaryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fulfillment.FulfillmentTasks"] = "PK_FulfillmentTasks",
        ["fulfillment.FulfillmentExceptions"] = "PK_FulfillmentExceptions",
        ["fulfillment.PickingSessions"] = "PK_PickingSessions",
        ["fulfillment.PickingLines"] = "PK_PickingLines",
        ["fulfillment.PickingLineScans"] = "PK_PickingLineScans",
        ["fulfillment.DeliveryAssignments"] = "PK_DeliveryAssignments",
        ["fulfillment.DeliveryAttempts"] = "PK_DeliveryAttempts",
        ["fulfillment.PickupHandovers"] = "PK_PickupHandovers",
        ["fulfillment.FailedDeliveryReturns"] = "PK_FailedDeliveryReturns",
        ["fulfillment.FailedDeliveryReturnLines"] = "PK_FailedDeliveryReturnLines",
        ["fulfillment.DeliveryReturnInspections"] = "PK_DeliveryReturnInspections"
    };

    private static readonly string[] ApprovedChecks =
    [
        "CK_FulfillmentTasks_TaskType_Code",
        "CK_FulfillmentTasks_TaskStatus_Code",
        "CK_FulfillmentExceptions_ExceptionType_Code",
        "CK_FulfillmentExceptions_ExceptionStatus_Code",
        "CK_PickingSessions_SessionStatus_Code",
        "CK_PickingLines_LineStatus_Code",
        "CK_PickingLines_PickedQuantity_Bounded",
        "CK_PickingLineScans_ScanResult_Code",
        "CK_PickingLineScans_ScannedBarcode_NotEmpty",
        "CK_DeliveryAssignments_AssignmentStatus_Code",
        "CK_DeliveryAttempts_AttemptStatus_Code",
        "CK_DeliveryAttempts_AttemptNumber_OnlyOne",
        "CK_PickupHandovers_VerificationMethod_Code",
        "CK_PickupHandovers_HandoverStatus_Code",
        "CK_FailedDeliveryReturns_ReturnStatus_Code",
        "CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive",
        "CK_DeliveryReturnInspections_InspectionOutcome_Code"
    ];

    private static readonly string[] UniqueIndexes =
    [
        "UX_FulfillmentTasks_OrderId_TaskType",
        "UX_PickingSessions_FulfillmentTaskId",
        "UX_PickingLines_PickingSessionId_OrderLineId",
        "UX_DeliveryAttempts_OrderId",
        "UX_PickupHandovers_FulfillmentTaskId",
        "UX_PickupHandovers_OrderId",
        "UX_FailedDeliveryReturns_DeliveryAttemptId",
        "UX_FailedDeliveryReturnLines_FailedDeliveryReturnId_OrderLineId"
    ];

    private static readonly string[] NonUniqueIndexes =
    [
        "IX_FulfillmentTasks_BranchId_TaskStatus_AssignedAtUtc",
        "IX_FulfillmentExceptions_FulfillmentTaskId_ExceptionStatus_ReportedAtUtc",
        "IX_PickingSessions_OrderId_StartedAtUtc",
        "IX_PickingLineScans_PickingLineId_ScannedAtUtc",
        "IX_DeliveryAssignments_DeliveryShiftCoordinatorId_AssignmentStatus",
        "IX_DeliveryReturnInspections_FailedDeliveryReturnLineId_InspectedAtUtc"
    ];

    // EF Core auto-creates supporting indexes for the two optional nullable inspection FKs.
    private static readonly string[] ForeignKeyConventionIndexes =
    [
        "IX_DeliveryReturnInspections_InventoryMovementId",
        "IX_DeliveryReturnInspections_InventoryQuarantineId"
    ];

    private static readonly string[] ForeignKeyPairs =
    [
        "fulfillment.PickingLines>fulfillment.PickingSessions",
        "fulfillment.PickingLineScans>fulfillment.PickingLines",
        "fulfillment.FailedDeliveryReturns>fulfillment.DeliveryAttempts",
        "fulfillment.FailedDeliveryReturnLines>fulfillment.FailedDeliveryReturns",
        "fulfillment.DeliveryReturnInspections>fulfillment.FailedDeliveryReturnLines",
        "fulfillment.DeliveryReturnInspections>inventory.InventoryMovements",
        "fulfillment.DeliveryReturnInspections>inventory.InventoryQuarantines"
    ];

    [Fact]
    public async Task Approved_Columns_Keys_Checks_Indexes_And_Foreign_Keys_Should_Be_Created()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchFulfillmentContracts");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        foreach (var table in Tables)
            Assert.Equal(PrimaryKeys[table], await ReadPrimaryKeyNameAsync(database, table));

        var approved = ReadApprovedTableColumns();
        foreach (var table in Tables)
        {
            var columns = await ReadColumnsAsync(database, table);
            var expected = approved[table];
            Assert.Equal(expected.Count, columns.Count);
            foreach (var column in columns)
            {
                var name = (string)column["Name"]!;
                Assert.True(expected.TryGetValue(name, out var definition), $"Unexpected column {table}.{name}");
                Assert.Equal(definition.Type, FormatSqlType(column));
                Assert.Equal(definition.Nullable, (bool)column["IsNullable"]!);
            }
        }

        var tableList = string.Join(", ", Tables.Select(t => $"OBJECT_ID('{t}')"));
        var checks = await database.QueryAsync(
            $"SELECT name AS Name FROM sys.check_constraints WHERE parent_object_id IN ({tableList})");
        Assert.Equal(ApprovedChecks.Order(), checks.Select(x => (string)x["Name"]!).Order());

        var indexes = await database.QueryAsync(
            "SELECT i.name AS Name, i.is_unique AS IsUnique FROM sys.indexes AS i " +
            $"WHERE i.object_id IN ({tableList}) AND i.is_primary_key = 0 AND i.is_unique_constraint = 0");
        Assert.Equal(UniqueIndexes.Order(),
            indexes.Where(x => (bool)x["IsUnique"]!)
                .Select(x => (string)x["Name"]!).Order());
        Assert.Equal(NonUniqueIndexes.Concat(ForeignKeyConventionIndexes).Order(),
            indexes.Where(x => !(bool)x["IsUnique"]!)
                .Select(x => (string)x["Name"]!).Order());

        var foreignKeys = await database.QueryAsync(
            "SELECT OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' + OBJECT_NAME(fk.parent_object_id) AS Dependent, " +
            "OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id) AS Principal, " +
            "fk.delete_referential_action_desc AS [Action] FROM sys.foreign_keys AS fk " +
            $"WHERE fk.parent_object_id IN ({tableList})");
        Assert.Equal(ForeignKeyPairs.Order(), foreignKeys
            .Select(x => $"{(string)x["Dependent"]!}>{(string)x["Principal"]!}").Order());
        Assert.All(foreignKeys, fk => Assert.Equal("NO_ACTION", (string)fk["Action"]!));
    }

    [Fact]
    public async Task Fulfillment_Execution_Should_Roundtrip_And_Enforce_Approved_Constraints()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchFulfillmentModel");
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.Zero));
        await using var context = CreateContext(database, clock);
        await context.Database.EnsureCreatedAsync();

        var now = clock.UtcNow.UtcDateTime;
        var branchId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var task = New<BranchFulfillmentTaskProjection>();
        Set(task, nameof(BranchFulfillmentTaskProjection.FulfillmentTaskId), taskId);
        Set(task, nameof(BranchFulfillmentTaskProjection.OrderId), orderId);
        Set(task, nameof(BranchFulfillmentTaskProjection.BranchId), branchId);
        Set(task, nameof(BranchFulfillmentTaskProjection.TaskType), (byte)1);
        Set(task, nameof(BranchFulfillmentTaskProjection.TaskStatus), (byte)2);
        Set(task, nameof(BranchFulfillmentTaskProjection.AssignedAtUtc), now);
        Set(task, nameof(BranchFulfillmentTaskProjection.CompletedAtUtc), null);
        context.Set<BranchFulfillmentTaskProjection>().Add(task);

        var exceptionId = Guid.NewGuid();
        var exception = New<BranchFulfillmentExceptionProjection>();
        Set(exception, nameof(BranchFulfillmentExceptionProjection.FulfillmentExceptionId), exceptionId);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.FulfillmentTaskId), taskId);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.OrderLineId), Guid.NewGuid());
        Set(exception, nameof(BranchFulfillmentExceptionProjection.ExceptionType), (byte)1);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.AffectedQuantity), 1m);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.ReportedByEmployeeId), employeeId);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.ReportedAtUtc), now);
        Set(exception, nameof(BranchFulfillmentExceptionProjection.Description), "Damaged item");
        Set(exception, nameof(BranchFulfillmentExceptionProjection.ExceptionStatus), (byte)1);
        context.Set<BranchFulfillmentExceptionProjection>().Add(exception);

        var coordinatorId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var assignment = New<BranchDeliveryAssignmentProjection>();
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.DeliveryAssignmentId), assignmentId);
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.FulfillmentTaskId), Guid.NewGuid());
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.DeliveryShiftCoordinatorId), coordinatorId);
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.DeliveryEmployeeId), employeeId);
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.AssignedByCoordinatorId), coordinatorId);
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.AssignedAtUtc), now);
        Set(assignment, nameof(BranchDeliveryAssignmentProjection.AssignmentStatus), (byte)1);
        context.Set<BranchDeliveryAssignmentProjection>().Add(assignment);

        var pickupOrderId = Guid.NewGuid();
        var pickupTaskId = Guid.NewGuid();
        var handover = New<BranchPickupHandoverProjection>();
        Set(handover, nameof(BranchPickupHandoverProjection.PickupHandoverId), Guid.NewGuid());
        Set(handover, nameof(BranchPickupHandoverProjection.FulfillmentTaskId), pickupTaskId);
        Set(handover, nameof(BranchPickupHandoverProjection.OrderId), pickupOrderId);
        Set(handover, nameof(BranchPickupHandoverProjection.HandedOverByEmployeeId), employeeId);
        Set(handover, nameof(BranchPickupHandoverProjection.CustomerIdentityVerified), true);
        Set(handover, nameof(BranchPickupHandoverProjection.VerificationMethod), (byte)1);
        Set(handover, nameof(BranchPickupHandoverProjection.HandedOverAtUtc), now);
        Set(handover, nameof(BranchPickupHandoverProjection.HandoverStatus), (byte)1);
        Set(handover, nameof(BranchPickupHandoverProjection.Notes), null);
        context.Set<BranchPickupHandoverProjection>().Add(handover);

        var orderLineId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var session = PickingSession.Create(taskId, orderId, employeeId, now);
        session.AddLine(orderLineId, productId, 3m);
        session.StartWork();
        session.RecordScan(session.Lines.Single().Id, "BARCODE-001", productId, 3m, employeeId, now.AddSeconds(5));
        session.Complete(now.AddMinutes(1));
        context.Set<PickingSession>().Add(session);

        var failedAttempt = DeliveryAttempt.Record(Guid.NewGuid(), assignmentId, 1, DeliveryAttemptStatus.Failed,
            now.AddMinutes(2), employeeId, "Customer unavailable", Guid.NewGuid());
        context.Set<DeliveryAttempt>().Add(failedAttempt);
        await context.SaveChangesAsync();

        var failedReturn = FailedDeliveryReturn.Receive(failedAttempt, employeeId, now.AddMinutes(3));
        var returnLine = failedReturn.AddLine(Guid.NewGuid(), productId, Guid.NewGuid(), 2m);
        var inspection = failedReturn.Inspect(returnLine.Id, 2m, DeliveryReturnInspectionOutcome.Sellable,
            employeeId, now.AddMinutes(4));
        context.Set<FailedDeliveryReturn>().Add(failedReturn);
        await context.SaveChangesAsync();
        context.Set<DeliveryReturnInspection>().Add(inspection);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var storedSession = await context.Set<PickingSession>()
            .Include(x => x.Lines).ThenInclude(x => x.Scans)
            .SingleAsync(x => x.Id == session.Id);
        Assert.Equal(PickingSessionStatus.Completed, storedSession.Status);
        Assert.Equal(now.AddMinutes(1), storedSession.CompletedAtUtc);
        var storedLine = Assert.Single(storedSession.Lines);
        Assert.Equal(FulfillmentLineStatus.Completed, storedLine.Status);
        Assert.Equal(productId, storedLine.PickedProductId);
        Assert.Equal(3m, storedLine.PickedQuantity);
        var storedScan = Assert.Single(storedLine.Scans);
        Assert.Equal("BARCODE-001", storedScan.ScannedBarcode);
        Assert.Equal(BarcodeScanResult.Match, storedScan.ScanResult);

        var storedTask = await context.Set<BranchFulfillmentTaskProjection>()
            .SingleAsync(x => x.FulfillmentTaskId == taskId);
        Assert.Equal((byte)1, storedTask.TaskType);
        Assert.Equal((byte)2, storedTask.TaskStatus);

        var storedException = await context.Set<BranchFulfillmentExceptionProjection>()
            .SingleAsync(x => x.FulfillmentExceptionId == exceptionId);
        Assert.Equal("Damaged item", storedException.Description);
        Assert.Equal(1m, storedException.AffectedQuantity);

        var storedAssignment = await context.Set<BranchDeliveryAssignmentProjection>()
            .SingleAsync(x => x.DeliveryAssignmentId == assignmentId);
        Assert.Equal((byte)1, storedAssignment.AssignmentStatus);

        var storedHandover = await context.Set<BranchPickupHandoverProjection>()
            .SingleAsync(x => x.FulfillmentTaskId == pickupTaskId);
        Assert.True(storedHandover.CustomerIdentityVerified);
        Assert.Equal((byte)1, storedHandover.HandoverStatus);

        var storedAttempt = await context.Set<DeliveryAttempt>()
            .SingleAsync(x => x.Id == failedAttempt.Id);
        Assert.Equal(DeliveryAttemptStatus.Failed, storedAttempt.Status);
        Assert.Equal("Customer unavailable", storedAttempt.FailureReason);

        var storedReturn = await context.Set<FailedDeliveryReturn>()
            .Include(x => x.Lines)
            .SingleAsync(x => x.Id == failedReturn.Id);
        Assert.Equal(FailedDeliveryReturnStatus.Inspected, storedReturn.Status);
        var storedReturnLine = Assert.Single(storedReturn.Lines);
        Assert.Equal(2m, storedReturnLine.ReturnedQuantity);
        var storedInspection = await context.Set<DeliveryReturnInspection>()
            .SingleAsync(x => x.Id == inspection.Id);
        Assert.Equal(returnLine.Id, storedInspection.ReturnLineId);
        Assert.Equal(DeliveryReturnInspectionOutcome.Sellable, storedInspection.Outcome);
        Assert.Null(context.Entry(storedInspection).Property("Notes").CurrentValue);
        Assert.Null(context.Entry(storedInspection).Property("InventoryMovementId").CurrentValue);
        Assert.Null(context.Entry(storedInspection).Property("InventoryQuarantineId").CurrentValue);

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FulfillmentTasks SET TaskType = 9 WHERE FulfillmentTaskId = '{taskId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FulfillmentTasks SET TaskStatus = 9 WHERE FulfillmentTaskId = '{taskId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FulfillmentExceptions SET ExceptionType = 9 WHERE FulfillmentExceptionId = '{exceptionId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FulfillmentExceptions SET ExceptionStatus = 9 WHERE FulfillmentExceptionId = '{exceptionId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingSessions SET SessionStatus = 9 WHERE PickingSessionId = '{session.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingLines SET LineStatus = 9 WHERE PickingLineId = '{storedLine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingLines SET PickedQuantity = OrderedQuantity + 1 WHERE PickingLineId = '{storedLine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingLines SET PickedQuantity = -1 WHERE PickingLineId = '{storedLine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingLineScans SET ScanResult = 9 WHERE PickingLineScanId = '{storedScan.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickingLineScans SET ScannedBarcode = '   ' WHERE PickingLineScanId = '{storedScan.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryAssignments SET AssignmentStatus = 9 WHERE DeliveryAssignmentId = '{assignmentId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryAttempts SET AttemptNumber = 2 WHERE DeliveryAttemptId = '{failedAttempt.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryAttempts SET AttemptStatus = 9 WHERE DeliveryAttemptId = '{failedAttempt.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickupHandovers SET VerificationMethod = 2 WHERE FulfillmentTaskId = '{pickupTaskId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.PickupHandovers SET HandoverStatus = 9 WHERE FulfillmentTaskId = '{pickupTaskId}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FailedDeliveryReturns SET ReturnStatus = 9 WHERE FailedDeliveryReturnId = '{failedReturn.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.FailedDeliveryReturnLines SET ReturnedQuantity = 0 WHERE FailedDeliveryReturnLineId = '{returnLine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryReturnInspections SET InspectionOutcome = 9 WHERE DeliveryReturnInspectionId = '{inspection.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryReturnInspections SET InventoryMovementId = '{Guid.NewGuid()}' WHERE DeliveryReturnInspectionId = '{inspection.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"UPDATE fulfillment.DeliveryReturnInspections SET InventoryQuarantineId = '{Guid.NewGuid()}' WHERE DeliveryReturnInspectionId = '{inspection.Id}'"));

        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.FulfillmentTasks (FulfillmentTaskId, OrderId, BranchId, TaskType, TaskStatus, AssignedAtUtc, CompletedAtUtc) " +
            $"VALUES (NEWID(), '{orderId}', '{branchId}', 1, 1, '{now:O}', NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.PickingSessions (PickingSessionId, FulfillmentTaskId, OrderId, PickedByEmployeeId, StartedAtUtc, CompletedAtUtc, SessionStatus) " +
            $"VALUES (NEWID(), '{taskId}', '{Guid.NewGuid()}', '{employeeId}', '{now:O}', NULL, 1)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.PickingLines (PickingLineId, PickingSessionId, OrderLineId, OrderedProductId, OrderedQuantity, PickedProductId, PickedQuantity, LineStatus) " +
            $"VALUES (NEWID(), '{session.Id}', '{orderLineId}', '{productId}', 3, NULL, 0, 1)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.DeliveryAttempts (DeliveryAttemptId, OrderId, DeliveryAssignmentId, AttemptNumber, AttemptStatus, AttemptedAtUtc, RecordedByEmployeeId, FailureReason, OperationId) " +
            $"VALUES (NEWID(), '{failedAttempt.OrderId}', '{assignmentId}', 1, 1, '{now:O}', '{employeeId}', NULL, '{Guid.NewGuid()}')"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.PickupHandovers (PickupHandoverId, FulfillmentTaskId, OrderId, HandedOverByEmployeeId, CustomerIdentityVerified, VerificationMethod, HandedOverAtUtc, HandoverStatus, Notes) " +
            $"VALUES (NEWID(), '{pickupTaskId}', '{Guid.NewGuid()}', '{employeeId}', 1, 1, '{now:O}', 1, NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.PickupHandovers (PickupHandoverId, FulfillmentTaskId, OrderId, HandedOverByEmployeeId, CustomerIdentityVerified, VerificationMethod, HandedOverAtUtc, HandoverStatus, Notes) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', '{pickupOrderId}', '{employeeId}', 1, 1, '{now:O}', 1, NULL)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.FailedDeliveryReturns (FailedDeliveryReturnId, DeliveryAttemptId, OrderId, ReceivedByEmployeeId, ReceivedAtUtc, ReturnStatus) " +
            $"VALUES (NEWID(), '{failedAttempt.Id}', '{failedAttempt.OrderId}', '{employeeId}', '{now:O}', 2)"));
        await AssertSqlErrorAsync(2601, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.FailedDeliveryReturnLines (FailedDeliveryReturnLineId, FailedDeliveryReturnId, OrderLineId, ProductId, ProductUnitId, ReturnedQuantity) " +
            $"VALUES (NEWID(), '{failedReturn.Id}', '{returnLine.OrderLineId}', '{productId}', '{returnLine.ProductUnitId}', 1)"));

        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM fulfillment.PickingSessions WHERE PickingSessionId = '{session.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM fulfillment.DeliveryAttempts WHERE DeliveryAttemptId = '{failedAttempt.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            $"DELETE FROM fulfillment.FailedDeliveryReturnLines WHERE FailedDeliveryReturnLineId = '{returnLine.Id}'"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.PickingLines (PickingLineId, PickingSessionId, OrderLineId, OrderedProductId, OrderedQuantity, PickedProductId, PickedQuantity, LineStatus) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', 1, NULL, 0, 1)"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.FailedDeliveryReturnLines (FailedDeliveryReturnLineId, FailedDeliveryReturnId, OrderLineId, ProductId, ProductUnitId, ReturnedQuantity) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', 1)"));
        await AssertSqlErrorAsync(547, () => database.ExecuteAsync(
            "INSERT INTO fulfillment.DeliveryReturnInspections (DeliveryReturnInspectionId, FailedDeliveryReturnLineId, InspectionOutcome, InspectedByEmployeeId, InspectedAtUtc, Notes, InventoryMovementId, InventoryQuarantineId) " +
            $"VALUES (NEWID(), '{Guid.NewGuid()}', 1, '{employeeId}', '{now:O}', NULL, NULL, NULL)"));
    }

    private static Dictionary<string, Dictionary<string, (string Type, bool Nullable)>> ReadApprovedTableColumns()
    {
        var result = new Dictionary<string, Dictionary<string, (string Type, bool Nullable)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in Tables)
            result[table] = new Dictionary<string, (string Type, bool Nullable)>(StringComparer.OrdinalIgnoreCase);
        var repositoryRoot = FindRepositoryRoot();
        using var csv = new TextFieldParser(Path.Combine(repositoryRoot, "docs", "technical-design",
            "approval-packages", "branch-column-source-register.csv"));
        csv.SetDelimiters(",");
        csv.HasFieldsEnclosedInQuotes = true;
        csv.ReadFields();
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields()!;
            if (!result.TryGetValue(row[0], out var columns)) continue;
            var storeType = row[3].Split(" COLLATE ", StringSplitOptions.TrimEntries)[0];
            columns[row[2]] = (storeType, row[4].Equals("Yes", StringComparison.OrdinalIgnoreCase));
        }
        return result;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static T New<T>() where T : class => (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;

    private static void Set(object entity, string propertyName, object? value) =>
        entity.GetType().GetProperty(propertyName)!.SetValue(entity, value);

    private static async Task<string> ReadPrimaryKeyNameAsync(SqlServer2025TestDatabase database, string table)
    {
        var rows = await database.QueryAsync(
            "SELECT kc.name AS Name FROM sys.key_constraints AS kc " +
            $"WHERE kc.parent_object_id = OBJECT_ID('{table}') AND kc.type = 'PK'");
        return (string)Assert.Single(rows)["Name"]!;
    }

    private static Task<IReadOnlyList<Dictionary<string, object?>>> ReadColumnsAsync(
        SqlServer2025TestDatabase database,
        string table) =>
        database.QueryAsync(
            "SELECT c.name AS Name, t.name AS TypeName, c.max_length AS MaxLength, c.precision AS [Precision], " +
            "c.scale AS Scale, c.is_nullable AS IsNullable " +
            "FROM sys.columns AS c JOIN sys.types AS t ON t.user_type_id = c.user_type_id " +
            $"WHERE c.object_id = OBJECT_ID('{table}')");

    private static string FormatSqlType(Dictionary<string, object?> column)
    {
        var typeName = (string)column["TypeName"]!;
        var maxLength = Convert.ToInt32(column["MaxLength"]);
        var precision = Convert.ToInt32(column["Precision"]);
        var scale = Convert.ToInt32(column["Scale"]);
        return typeName switch
        {
            "timestamp" => "rowversion",
            "nvarchar" => $"nvarchar({maxLength / 2})",
            "char" => $"char({maxLength})",
            "decimal" => $"decimal({precision},{scale})",
            "datetime2" => $"datetime2({scale})",
            _ => typeName
        };
    }

    private static BranchDbContext CreateContext(SqlServer2025TestDatabase database, FixedClock clock) =>
        new(new DbContextOptionsBuilder<BranchDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options, clock);

    private static async Task AssertSqlErrorAsync(int expectedNumber, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            var sqlException = FindSqlException(exception);
            Assert.True(
                sqlException is not null,
                $"Expected SQL Server error {expectedNumber}, got {exception.GetType().Name}: {exception.Message}");
            Assert.Equal(expectedNumber, sqlException!.Number);
            return;
        }

        throw new InvalidOperationException($"Expected SQL Server error {expectedNumber}, but no exception was thrown.");
    }

    private static SqlException? FindSqlException(Exception exception) =>
        exception switch
        {
            SqlException sqlException => sqlException,
            { InnerException: { } innerException } => FindSqlException(innerException),
            _ => null
        };

    /// <summary>
    /// يوفّر لحظة UTC ثابتة لبناء دورة حياة التجهيز المختبرة.
    /// </summary>
    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
