using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقود F-50-01..04:
/// سلامة موافقات المصروفات، أصول/تكليفات الصيانة، إيداعات النقد، ومفاتيح هوية الممثلين.
/// هذه DDL معزولة لإثبات سلوك المفاتيح؛ لا تمثل نشر مخطط الإنتاج أو EF Core أو migrations.
/// </summary>
public sealed class OperationsMaintenanceIntegrityContractTests
{
    private static readonly Guid BranchA = Guid.Parse("a5000000-0000-0000-0000-000000000001");
    private static readonly Guid BranchB = Guid.Parse("a5000000-0000-0000-0000-000000000002");
    private static readonly Guid UserId = Guid.Parse("b5000000-0000-0000-0000-000000000001");
    private static readonly Guid UnknownUserId = Guid.Parse("b5000000-0000-0000-0000-000000000099");
    private static readonly Guid EmployeeId = Guid.Parse("c5000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Expense_execution_cannot_reference_an_approval_for_another_request()
    {
        await using var db = await CreateAsync("F50ExpenseApprovalTuple");
        await db.ExecuteAsync($"""
            INSERT auth.Users VALUES ('{UserId}');
            INSERT operations.ExpenseRequests VALUES
              ('d5000000-0000-0000-0000-000000000001'),
              ('d5000000-0000-0000-0000-000000000002');
            INSERT operations.ExpenseApprovals VALUES
              ('e5000000-0000-0000-0000-000000000001','d5000000-0000-0000-0000-000000000001','{UserId}'),
              ('e5000000-0000-0000-0000-000000000002','d5000000-0000-0000-0000-000000000002','{UserId}');
            """);

        await db.ExecuteAsync($"""
            INSERT operations.ExpenseExecutions
              (ExpenseExecutionId, ExpenseRequestId, ApprovedExpenseApprovalId, ReviewedByUserId)
            VALUES ('f5000000-0000-0000-0000-000000000001',
                    'd5000000-0000-0000-0000-000000000001',
                    'e5000000-0000-0000-0000-000000000001','{UserId}');
            """);

        await AssertSqlViolationAsync(db, $"""
            INSERT operations.ExpenseExecutions
              (ExpenseExecutionId, ExpenseRequestId, ApprovedExpenseApprovalId, ReviewedByUserId)
            VALUES ('f5000000-0000-0000-0000-000000000002',
                    'd5000000-0000-0000-0000-000000000001',
                    'e5000000-0000-0000-0000-000000000002','{UserId}');
            """);

        await AssertSqlViolationAsync(db, """
            DELETE operations.ExpenseApprovals
            WHERE ExpenseApprovalId='e5000000-0000-0000-0000-000000000001';
            """);
        await AssertFkCatalogAsync(db, "FK_ExpenseExecutions_Approval_Request");
    }

    [Fact]
    public async Task Maintenance_asset_and_assignment_tuples_must_belong_to_the_same_branch_and_request()
    {
        await using var db = await CreateAsync("F50MaintenanceTuples");
        await db.ExecuteAsync($"""
            INSERT org.Branches VALUES ('{BranchA}'),('{BranchB}');
            INSERT maintenance.MaintainableAssets VALUES
              ('11000000-0000-0000-0000-000000000001','{BranchA}'),
              ('11000000-0000-0000-0000-000000000002','{BranchB}');
            INSERT maintenance.MaintenanceRequests VALUES
              ('12000000-0000-0000-0000-000000000001','{BranchA}',NULL),
              ('12000000-0000-0000-0000-000000000002','{BranchA}','11000000-0000-0000-0000-000000000001');
            INSERT auth.Users VALUES ('{UserId}');
            INSERT maintenance.MaintenanceAssignments
              (MaintenanceAssignmentId, MaintenanceRequestId, AssignedByUserId)
            VALUES ('13000000-0000-0000-0000-000000000001',
                    '12000000-0000-0000-0000-000000000001','{UserId}');
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, MaintenanceAssignmentId)
            VALUES ('14000000-0000-0000-0000-000000000001',
                    '12000000-0000-0000-0000-000000000001',
                    '13000000-0000-0000-0000-000000000001');

            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, MaintenanceAssignmentId,
               BranchOperationalConfirmation, ConfirmedByEmployeeId, ConfirmedAtUtc,
               ConfirmationOperationId)
            VALUES ('14000000-0000-0000-0000-000000000003',
                    '12000000-0000-0000-0000-000000000001',
                    '13000000-0000-0000-0000-000000000001',
                    1, '{EmployeeId}', '2026-12-13T10:00:00.000',
                    '14000000-0000-0000-0000-000000000003');
            """);

        await AssertSqlViolationAsync(db, """
            INSERT maintenance.MaintenanceRequests VALUES
              ('12000000-0000-0000-0000-000000000003',
               'a5000000-0000-0000-0000-000000000001',
               '11000000-0000-0000-0000-000000000002');
            """);
        await AssertSqlViolationAsync(db, """
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, MaintenanceAssignmentId)
            VALUES ('14000000-0000-0000-0000-000000000002',
                    '12000000-0000-0000-0000-000000000002',
                    '13000000-0000-0000-0000-000000000001');
            """);

        await AssertSqlViolationAsync(db, $"""
            INSERT maintenance.MaintenanceWorkLogs
              (MaintenanceWorkLogId, MaintenanceRequestId, MaintenanceAssignmentId,
               BranchOperationalConfirmation, ConfirmedAtUtc, ConfirmationOperationId)
            VALUES ('14000000-0000-0000-0000-000000000004',
                    '12000000-0000-0000-0000-000000000001',
                    '13000000-0000-0000-0000-000000000001',
                    1, '2026-12-13T10:01:00.000',
                    '14000000-0000-0000-0000-000000000004');
            """);
        await AssertFkCatalogAsync(db, "FK_MaintenanceRequests_Branch_Asset");
        await AssertFkCatalogAsync(db, "FK_F50_WorkLog_Request_Assignment");
        await AssertCheckCatalogAsync(db, "CK_MaintenanceWorkLogs_BranchConfirmation_Complete");
    }

    [Fact]
    public async Task Cash_deposit_lines_must_match_deposit_branch_and_unique_source_facts()
    {
        await using var db = await CreateAsync("F50CashDepositTuples");
        await db.ExecuteAsync($"""
            INSERT operations.CashDeposits (CashDepositId, SourceBranchId) VALUES
              ('21000000-0000-0000-0000-000000000001','{BranchA}'),
              ('21000000-0000-0000-0000-000000000002','{BranchB}');
            INSERT sales.CashierShifts VALUES ('{BranchA}','22000000-0000-0000-0000-000000000001'),('{BranchA}','22000000-0000-0000-0000-000000000002');
            INSERT sales.CashDrawerReconciliations VALUES ('{BranchA}','23000000-0000-0000-0000-000000000001'),('{BranchA}','23000000-0000-0000-0000-000000000002');
            INSERT operations.CashDepositLines
              (CashDepositLineId,CashDepositId,SourceBranchId,CashierShiftId,CashDrawerReconciliationId,SourceBranchOperationId)
            VALUES ('24000000-0000-0000-0000-000000000001',
                    '21000000-0000-0000-0000-000000000001','{BranchA}',
                    '22000000-0000-0000-0000-000000000001',
                    '23000000-0000-0000-0000-000000000001',
                    '25000000-0000-0000-0000-000000000001');
            """);

        await AssertSqlViolationAsync(db, $"""
            INSERT operations.CashDepositLines
              (CashDepositLineId,CashDepositId,SourceBranchId,CashierShiftId,CashDrawerReconciliationId,SourceBranchOperationId)
            VALUES ('24000000-0000-0000-0000-000000000002',
                    '21000000-0000-0000-0000-000000000002','{BranchB}',
                    '22000000-0000-0000-0000-000000000002',
                    '23000000-0000-0000-0000-000000000002',
                    '25000000-0000-0000-0000-000000000002');
            """);
        await AssertSqlViolationAsync(db, $"""
            INSERT operations.CashDepositLines
              (CashDepositLineId,CashDepositId,SourceBranchId,CashierShiftId,CashDrawerReconciliationId,SourceBranchOperationId)
            VALUES ('24000000-0000-0000-0000-000000000003',
                    '21000000-0000-0000-0000-000000000001','{BranchA}',
                    '22000000-0000-0000-0000-000000000001',
                    '23000000-0000-0000-0000-000000000001',
                    '25000000-0000-0000-0000-000000000003');
            """, expectedNumber: 2627);
        await AssertFkCatalogAsync(db, "FK_CashDepositLines_SourceBranch_Shift");
        await AssertFkCatalogAsync(db, "FK_CashDepositLines_SourceBranch_Reconciliation");
    }

    [Fact]
    public async Task Central_typed_actor_foreign_keys_are_local_enabled_trusted_and_no_action()
    {
        await using var db = await CreateAsync("F50CentralActorMatrix");
        await db.ExecuteAsync($"""
            INSERT auth.Users VALUES ('{UserId}');
            INSERT org.Employees VALUES ('{EmployeeId}');
            INSERT org.Branches VALUES ('{BranchA}');
            INSERT operations.ExpenseRequests VALUES ('32000000-0000-0000-0000-000000000001');
            INSERT maintenance.MaintenanceRequests VALUES ('36000000-0000-0000-0000-000000000001','{BranchA}',NULL);
            INSERT operations.ExpenseApprovals VALUES
              ('31000000-0000-0000-0000-000000000001','32000000-0000-0000-0000-000000000001','{UserId}');
            INSERT operations.ExpenseExecutions VALUES
              ('33000000-0000-0000-0000-000000000001','32000000-0000-0000-0000-000000000001','31000000-0000-0000-0000-000000000001','{UserId}');
            INSERT operations.CashDeposits VALUES
              ('34000000-0000-0000-0000-000000000001','{BranchA}','{UserId}','{UserId}');
            INSERT maintenance.MaintenanceAssignments VALUES
              ('35000000-0000-0000-0000-000000000001','36000000-0000-0000-0000-000000000001','{UserId}');
            INSERT alerts.AlertDefinitions VALUES ('37000000-0000-0000-0000-000000000001','{UserId}');
            INSERT alerts.AlertRecipients VALUES ('38000000-0000-0000-0000-000000000001','{EmployeeId}');
            INSERT alerts.AlertAcknowledgements VALUES ('39000000-0000-0000-0000-000000000001','{UserId}');
            INSERT alerts.AlertActions VALUES ('3a000000-0000-0000-0000-000000000001','{UserId}');
            INSERT audit.SecurityEventReviews VALUES ('3b000000-0000-0000-0000-000000000001','{UserId}');
            INSERT reporting.ReportRunRecords VALUES ('3c000000-0000-0000-0000-000000000001','{UserId}');
            """);

        await AssertSqlViolationAsync(db, $"""
            INSERT operations.CashDeposits VALUES
              ('34000000-0000-0000-0000-000000000002','{BranchA}','{UnknownUserId}',NULL);
            """);
        await AssertSqlViolationAsync(db, $"""
            INSERT alerts.AlertRecipients VALUES
              ('38000000-0000-0000-0000-000000000002','{Guid.NewGuid()}');
            """);

        var rows = await db.QueryAsync("""
            SELECT fk.name AS ForeignKeyName, fk.delete_referential_action AS DeleteAction,
                   fk.is_disabled AS IsDisabled, fk.is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys fk
            WHERE fk.name LIKE 'FK_F50_Actor_%'
            ORDER BY fk.name;
            """);
        Assert.Equal(11, rows.Count);
        Assert.All(rows, row =>
        {
            Assert.Equal((byte)0, Convert.ToByte(row["DeleteAction"]));
            Assert.False(Convert.ToBoolean(row["IsDisabled"]));
            Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
        });
        await AssertSqlViolationAsync(db, $"DELETE auth.Users WHERE UserId='{UserId}';");
        await AssertSqlViolationAsync(db, $"DELETE org.Employees WHERE EmployeeId='{EmployeeId}';");
    }

    private static async Task<SqlServer2025TestDatabase> CreateAsync(string name)
    {
        var db = await SqlServer2025TestDatabase.CreateAsync(name);
        Assert.StartsWith("17.", db.ProductVersion);
        foreach (var schema in new[] { "auth", "org", "operations", "maintenance", "sales", "alerts", "audit", "reporting" })
        {
            await db.ExecuteAsync($"CREATE SCHEMA {schema};");
        }
        await db.ExecuteAsync(Schema);
        return db;
    }

    private static async Task AssertSqlViolationAsync(SqlServer2025TestDatabase db, string sql, int expectedNumber = 547)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => db.ExecuteAsync(sql));
        Assert.Equal(expectedNumber, exception.Number);
    }

    private static async Task AssertCheckCatalogAsync(SqlServer2025TestDatabase db, string name)
    {
        var rows = await db.QueryAsync($"""
            SELECT is_disabled AS IsDisabled, is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints WHERE name='{name}';
            """);
        var row = Assert.Single(rows);
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
    }

    private static async Task AssertFkCatalogAsync(SqlServer2025TestDatabase db, string name)
    {
        var rows = await db.QueryAsync($"""
            SELECT delete_referential_action AS DeleteAction, is_disabled AS IsDisabled,
                   is_not_trusted AS IsNotTrusted
            FROM sys.foreign_keys WHERE name='{name}';
            """);
        var row = Assert.Single(rows);
        Assert.Equal((byte)0, Convert.ToByte(row["DeleteAction"]));
        Assert.False(Convert.ToBoolean(row["IsDisabled"]));
        Assert.False(Convert.ToBoolean(row["IsNotTrusted"]));
    }

    private const string Schema = """
        CREATE TABLE auth.Users(UserId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE org.Employees(EmployeeId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE org.Branches(BranchId uniqueidentifier NOT NULL PRIMARY KEY);

        CREATE TABLE operations.ExpenseRequests(ExpenseRequestId uniqueidentifier NOT NULL PRIMARY KEY);
        CREATE TABLE operations.ExpenseApprovals(
          ExpenseApprovalId uniqueidentifier NOT NULL PRIMARY KEY,
          ExpenseRequestId uniqueidentifier NOT NULL,
          DecidedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT UQ_F50_ExpenseApproval_Request UNIQUE(ExpenseApprovalId,ExpenseRequestId),
          CONSTRAINT FK_F50_ExpenseApproval_Request FOREIGN KEY(ExpenseRequestId) REFERENCES operations.ExpenseRequests(ExpenseRequestId) ON DELETE NO ACTION,
          CONSTRAINT FK_F50_Actor_ExpenseApproval FOREIGN KEY(DecidedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE operations.ExpenseExecutions(
          ExpenseExecutionId uniqueidentifier NOT NULL PRIMARY KEY,
          ExpenseRequestId uniqueidentifier NOT NULL,
          ApprovedExpenseApprovalId uniqueidentifier NOT NULL,
          ReviewedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_ExpenseExecutions_Request FOREIGN KEY(ExpenseRequestId) REFERENCES operations.ExpenseRequests(ExpenseRequestId) ON DELETE NO ACTION,
          CONSTRAINT FK_ExpenseExecutions_Approval FOREIGN KEY(ApprovedExpenseApprovalId) REFERENCES operations.ExpenseApprovals(ExpenseApprovalId) ON DELETE NO ACTION,
          CONSTRAINT FK_ExpenseExecutions_Approval_Request FOREIGN KEY(ApprovedExpenseApprovalId,ExpenseRequestId) REFERENCES operations.ExpenseApprovals(ExpenseApprovalId,ExpenseRequestId) ON DELETE NO ACTION,
          CONSTRAINT FK_F50_Actor_ExpenseExecution FOREIGN KEY(ReviewedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE operations.CashDeposits(
          CashDepositId uniqueidentifier NOT NULL PRIMARY KEY, SourceBranchId uniqueidentifier NOT NULL,
          ReceivedByUserId uniqueidentifier NULL, ReviewedByUserId uniqueidentifier NULL,
          CONSTRAINT UQ_F50_CashDeposit_Branch UNIQUE(CashDepositId,SourceBranchId),
          CONSTRAINT FK_F50_Actor_CashDepositReceived FOREIGN KEY(ReceivedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION,
          CONSTRAINT FK_F50_Actor_CashDepositReviewed FOREIGN KEY(ReviewedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE sales.CashierShifts(
          SourceBranchId uniqueidentifier NOT NULL, SourceRecordId uniqueidentifier NOT NULL,
          CONSTRAINT PK_F50_CashierShift PRIMARY KEY(SourceBranchId,SourceRecordId));
        CREATE TABLE sales.CashDrawerReconciliations(
          SourceBranchId uniqueidentifier NOT NULL, SourceRecordId uniqueidentifier NOT NULL,
          CONSTRAINT PK_F50_CashDrawerReconciliation PRIMARY KEY(SourceBranchId,SourceRecordId));
        CREATE TABLE operations.CashDepositLines(
          CashDepositLineId uniqueidentifier NOT NULL PRIMARY KEY, CashDepositId uniqueidentifier NOT NULL,
          SourceBranchId uniqueidentifier NOT NULL, CashierShiftId uniqueidentifier NOT NULL,
          CashDrawerReconciliationId uniqueidentifier NOT NULL, SourceBranchOperationId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_CashDepositLine_DepositId FOREIGN KEY(CashDepositId) REFERENCES operations.CashDeposits(CashDepositId) ON DELETE NO ACTION,
          CONSTRAINT FK_F50_CashDepositLine_Deposit FOREIGN KEY(CashDepositId,SourceBranchId) REFERENCES operations.CashDeposits(CashDepositId,SourceBranchId) ON DELETE NO ACTION,
          CONSTRAINT FK_CashDepositLines_SourceBranch_Shift FOREIGN KEY(SourceBranchId,CashierShiftId) REFERENCES sales.CashierShifts(SourceBranchId,SourceRecordId) ON DELETE NO ACTION,
          CONSTRAINT FK_CashDepositLines_SourceBranch_Reconciliation FOREIGN KEY(SourceBranchId,CashDrawerReconciliationId) REFERENCES sales.CashDrawerReconciliations(SourceBranchId,SourceRecordId) ON DELETE NO ACTION,
          CONSTRAINT UX_CashDepositLines_CashierShiftId UNIQUE(CashierShiftId),
          CONSTRAINT UX_CashDepositLines_CashDrawerReconciliationId UNIQUE(CashDrawerReconciliationId),
          CONSTRAINT UX_CashDepositLines_SourceBranchId_SourceBranchOperationId UNIQUE(SourceBranchId,SourceBranchOperationId));

        CREATE TABLE maintenance.MaintainableAssets(
          MaintainableAssetId uniqueidentifier NOT NULL PRIMARY KEY, BranchId uniqueidentifier NOT NULL,
          CONSTRAINT UQ_F50_Asset_Branch UNIQUE(BranchId,MaintainableAssetId));
        ALTER TABLE maintenance.MaintainableAssets ADD CONSTRAINT FK_F50_Asset_Branch FOREIGN KEY(BranchId) REFERENCES org.Branches(BranchId) ON DELETE NO ACTION;
        CREATE TABLE maintenance.MaintenanceRequests(
          MaintenanceRequestId uniqueidentifier NOT NULL PRIMARY KEY, BranchId uniqueidentifier NOT NULL,
          MaintainableAssetId uniqueidentifier NULL,
          CONSTRAINT FK_F50_MaintenanceRequest_Asset FOREIGN KEY(MaintainableAssetId) REFERENCES maintenance.MaintainableAssets(MaintainableAssetId) ON DELETE NO ACTION,
          CONSTRAINT FK_MaintenanceRequests_Branch_Asset FOREIGN KEY(BranchId,MaintainableAssetId) REFERENCES maintenance.MaintainableAssets(BranchId,MaintainableAssetId) ON DELETE NO ACTION);
        CREATE TABLE maintenance.MaintenanceAssignments(
          MaintenanceAssignmentId uniqueidentifier NOT NULL PRIMARY KEY, MaintenanceRequestId uniqueidentifier NOT NULL,
          AssignedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT UQ_F50_Assignment_Request UNIQUE(MaintenanceRequestId,MaintenanceAssignmentId),
          CONSTRAINT FK_F50_Assignment_Request FOREIGN KEY(MaintenanceRequestId) REFERENCES maintenance.MaintenanceRequests(MaintenanceRequestId) ON DELETE NO ACTION,
          CONSTRAINT FK_F50_Actor_Assignment FOREIGN KEY(AssignedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE maintenance.MaintenanceWorkLogs(
          MaintenanceWorkLogId uniqueidentifier NOT NULL PRIMARY KEY, MaintenanceRequestId uniqueidentifier NOT NULL,
          MaintenanceAssignmentId uniqueidentifier NOT NULL,
          BranchOperationalConfirmation bit NULL, ConfirmedByEmployeeId uniqueidentifier NULL,
          ConfirmedAtUtc datetime2(3) NULL, ConfirmationOperationId uniqueidentifier NULL,
          ConfirmationNotes nvarchar(1000) NULL, RowVersion rowversion NOT NULL,
          CONSTRAINT FK_F50_WorkLog_Request_Assignment FOREIGN KEY(MaintenanceRequestId,MaintenanceAssignmentId) REFERENCES maintenance.MaintenanceAssignments(MaintenanceRequestId,MaintenanceAssignmentId) ON DELETE NO ACTION,
          CONSTRAINT CK_MaintenanceWorkLogs_BranchConfirmation_Complete CHECK
          ((BranchOperationalConfirmation IS NULL AND ConfirmedByEmployeeId IS NULL AND ConfirmedAtUtc IS NULL AND ConfirmationOperationId IS NULL)
           OR (BranchOperationalConfirmation IS NOT NULL AND ConfirmedByEmployeeId IS NOT NULL AND ConfirmedAtUtc IS NOT NULL AND ConfirmationOperationId IS NOT NULL)));
        
        CREATE TABLE alerts.AlertDefinitions(AlertDefinitionId uniqueidentifier NOT NULL PRIMARY KEY,CreatedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_AlertDefinition FOREIGN KEY(CreatedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE alerts.AlertRecipients(AlertRecipientId uniqueidentifier NOT NULL PRIMARY KEY,EmployeeId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_AlertRecipient FOREIGN KEY(EmployeeId) REFERENCES org.Employees(EmployeeId) ON DELETE NO ACTION);
        CREATE TABLE alerts.AlertAcknowledgements(AlertAcknowledgementId uniqueidentifier NOT NULL PRIMARY KEY,AcknowledgedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_AlertAcknowledgement FOREIGN KEY(AcknowledgedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE alerts.AlertActions(AlertActionId uniqueidentifier NOT NULL PRIMARY KEY,RecordedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_AlertAction FOREIGN KEY(RecordedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE audit.SecurityEventReviews(SecurityEventReviewId uniqueidentifier NOT NULL PRIMARY KEY,ReviewedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_SecurityEventReview FOREIGN KEY(ReviewedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        CREATE TABLE reporting.ReportRunRecords(ReportRunRecordId uniqueidentifier NOT NULL PRIMARY KEY,RequestedByUserId uniqueidentifier NOT NULL,
          CONSTRAINT FK_F50_Actor_ReportRunRecord FOREIGN KEY(RequestedByUserId) REFERENCES auth.Users(UserId) ON DELETE NO ACTION);
        """;
}
