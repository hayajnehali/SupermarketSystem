using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Operations.ExpenseExecutions;

/// <summary>
/// حالات إرسال وتنفيذ المصروف بعد موافقة Central.
/// </summary>
public enum ExpenseExecutionStatus : byte { SubmittedForReview = 1, Reviewed = 2, ReturnedForCorrection = 3 }

/// <summary>
/// سجل تنفيذ مصروف فعلي واحد مرتبط بقرار الموافقة والعملية الفرعية.
/// </summary>
public sealed class ExpenseExecution : AggregateRoot
{
    private ExpenseExecution() { }
    public Guid ExpenseRequestId { get; private set; }
    public Guid SourceBranchId { get; private set; }
    public Guid ApprovedExpenseApprovalId { get; private set; }
    public Guid OperationId { get; private set; }
    public decimal ActualAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "JOD";
    public Guid ExecutedByEmployeeId { get; private set; }
    public DateTime ExecutedAtUtc { get; private set; }
    public ExpenseExecutionStatus Status { get; private set; }
    internal static ExpenseExecution Create(Guid requestId, Guid branchId, Guid approvalId, Guid operationId, decimal amount, Guid employeeId, DateTime atUtc) => new() { ExpenseRequestId = requestId, SourceBranchId = branchId, ApprovedExpenseApprovalId = approvalId, OperationId = operationId, ActualAmount = amount, ExecutedByEmployeeId = employeeId, ExecutedAtUtc = atUtc, Status = ExpenseExecutionStatus.SubmittedForReview };
    public void Review(bool accepted) { if (Status != ExpenseExecutionStatus.SubmittedForReview) throw new InvalidOperationException("Execution is already reviewed."); Status = accepted ? ExpenseExecutionStatus.Reviewed : ExpenseExecutionStatus.ReturnedForCorrection; }
}
