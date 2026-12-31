using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Operations.CashDeposits;

/// <summary>
/// حالات استلام وإيداع ومراجعة نقد فروع المتاجر.
/// </summary>
public enum CashDepositStatus : byte { Expected = 1, Received = 2, Difference = 3, Banked = 4, Reviewed = 5, Closed = 6 }

/// <summary>
/// سطر ربط مبلغ الإيداع بتسوية درج ووردية واحدة من الفرع نفسه.
/// </summary>
public sealed class CashDepositLine : EntityBase
{
    private CashDepositLine() { }
    public Guid CashierShiftId { get; private set; }
    public Guid CashDrawerReconciliationId { get; private set; }
    public decimal SourceCashAmount { get; private set; }
    public decimal IncludedAmount { get; private set; }
    public Guid SourceBranchOperationId { get; private set; }
    internal static CashDepositLine Create(Guid shiftId, Guid reconciliationId, decimal source, decimal included, Guid operationId)
    { if (shiftId == Guid.Empty || reconciliationId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Shift, reconciliation and operation identities are required."); if (source < 0 || included <= 0 || included > source) throw new ArgumentOutOfRangeException(nameof(included)); return new() { CashierShiftId = shiftId, CashDrawerReconciliationId = reconciliationId, SourceCashAmount = source, IncludedAmount = included, SourceBranchOperationId = operationId }; }
}

/// <summary>
/// يدير إيداع نقد الفرع واستلامه ومراجعته وإغلاقه مع ربطه بمصادر التسوية.
/// </summary>
public sealed class CashDeposit : AggregateRoot
{
    private readonly List<CashDepositLine> _lines = [];
    private CashDeposit() { }
    public string DepositNumber { get; private set; } = string.Empty;
    public Guid SourceBranchId { get; private set; }
    public DateOnly DepositDate { get; private set; }
    public decimal ExpectedAmount { get; private set; }
    public decimal ReceivedAmount { get; private set; }
    public decimal DifferenceAmount { get; private set; }
    public CashDepositStatus Status { get; private set; }
    public string? BankReference { get; private set; }
    public string? ReviewNotes { get; private set; }
    public Guid? ReceivedByUserId { get; private set; }
    public DateTime? ReceivedAtUtc { get; private set; }
    public IReadOnlyCollection<CashDepositLine> Lines => _lines.AsReadOnly();
    public static CashDeposit Create(string number, Guid branchId, DateOnly depositDate, decimal expected)
    { ArgumentException.ThrowIfNullOrWhiteSpace(number); if (number.Length > 50) throw new ArgumentOutOfRangeException(nameof(number)); if (branchId == Guid.Empty) throw new ArgumentException("Branch identity is required.", nameof(branchId)); if (expected < 0) throw new ArgumentOutOfRangeException(nameof(expected)); return new() { DepositNumber = number, SourceBranchId = branchId, DepositDate = depositDate, ExpectedAmount = expected, Status = CashDepositStatus.Expected }; }
    public CashDepositLine AddLine(Guid sourceBranchId, Guid shiftId, Guid reconciliationId, decimal source, decimal included, Guid operationId)
    { EnsureOpen(); if (sourceBranchId != SourceBranchId) throw new ArgumentException("Line source branch must match the deposit.", nameof(sourceBranchId)); if (_lines.Any(x => x.CashierShiftId == shiftId || x.CashDrawerReconciliationId == reconciliationId || x.SourceBranchOperationId == operationId)) throw new InvalidOperationException("Cash source facts may be included only once."); var line = CashDepositLine.Create(shiftId, reconciliationId, source, included, operationId); _lines.Add(line); return line; }
    public void Receive(decimal amount, Guid actor, DateTime atUtc)
    { EnsureOpen(); if (_lines.Count == 0) throw new InvalidOperationException("A cash deposit requires source reconciliation lines."); if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount)); if (actor == Guid.Empty) throw new ArgumentException("Receiving actor is required.", nameof(actor)); EnsureUtc(atUtc); ReceivedAmount = amount; DifferenceAmount = amount - ExpectedAmount; ReceivedByUserId = actor; ReceivedAtUtc = atUtc; Status = DifferenceAmount == 0 ? CashDepositStatus.Received : CashDepositStatus.Difference; }
    public void RecordBankDeposit(string reference) { if (Status is not (CashDepositStatus.Received or CashDepositStatus.Difference)) throw new InvalidOperationException("Only a received deposit can be banked."); ArgumentException.ThrowIfNullOrWhiteSpace(reference); if (reference.Length > 150) throw new ArgumentOutOfRangeException(nameof(reference)); BankReference = reference; Status = CashDepositStatus.Banked; }
    public void Review(string notes) { if (Status is not (CashDepositStatus.Banked or CashDepositStatus.Difference or CashDepositStatus.Received)) throw new InvalidOperationException("Deposit cannot be reviewed in its current state."); if (DifferenceAmount != 0 && string.IsNullOrWhiteSpace(notes)) throw new ArgumentException("A difference requires review notes.", nameof(notes)); if (notes?.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes)); ReviewNotes = notes; Status = CashDepositStatus.Reviewed; }
    public void Close() { if (Status != CashDepositStatus.Reviewed) throw new InvalidOperationException("Only a reviewed deposit can be closed."); Status = CashDepositStatus.Closed; }
    private void EnsureOpen() { if (Status != CashDepositStatus.Expected) throw new InvalidOperationException("Source lines can only be added before receipt."); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
