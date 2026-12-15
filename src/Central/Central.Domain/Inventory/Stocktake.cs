using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Inventory;

public enum StocktakeType : byte { Full = 1, Partial = 2, Surprise = 3 }
public enum StocktakeStatus : byte { Draft = 1, Freezing = 2, Counting = 3, Recount = 4, Investigation = 5, AwaitingClosure = 6, Closed = 7, Cancelled = 8 }

/// <summary>
/// سطر نطاق الجرد؛ يحتفظ بالكمية المتوقعة كلقطة بعد تأكيد تجميد الفرع.
/// </summary>
public sealed class StocktakeScopeLine : EntityBase
{
    private StocktakeScopeLine() { }
    public Guid ProductId { get; private set; }
    public Guid? WarehouseLocationId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public decimal? ExpectedQuantitySnapshot { get; private set; }
    public int ScopeSequence { get; private set; }
    internal static StocktakeScopeLine Create(Guid productId, Guid? locationId, Guid unitId, int sequence)
    {
        if (productId == Guid.Empty || unitId == Guid.Empty || locationId == Guid.Empty) throw new ArgumentException("Product, unit and optional location identities must be valid.");
        if (sequence <= 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        return new StocktakeScopeLine { ProductId = productId, WarehouseLocationId = locationId, ProductUnitId = unitId, ScopeSequence = sequence };
    }
    internal void CaptureExpectedQuantity(decimal quantity)
    {
        if (ExpectedQuantitySnapshot.HasValue) throw new InvalidOperationException("Expected quantity snapshot is immutable once captured.");
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        ExpectedQuantitySnapshot = quantity;
    }
}

/// <summary>
/// جذر جرد مركزي؛ يدير التجميد والعد والتحقيق والإغلاق، بينما تنفيذ قفل الحركة الفعلي في Branch.
/// </summary>
public sealed class Stocktake : AggregateRoot
{
    private readonly List<StocktakeScopeLine> _scopeLines = [];
    private Stocktake() { }
    public Guid BranchId { get; private set; }
    public string StocktakeCode { get; private set; } = string.Empty;
    public StocktakeType Type { get; private set; }
    public StocktakeStatus Status { get; private set; } = StocktakeStatus.Draft;
    public DateTime CreatedAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? FreezeRequestedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }
    public IReadOnlyCollection<StocktakeScopeLine> ScopeLines => _scopeLines.AsReadOnly();

    public static Stocktake Create(Guid branchId, string code, StocktakeType type, Guid actorId, DateTime createdAtUtc)
    {
        Identity(branchId, nameof(branchId)); Identity(actorId, nameof(actorId)); Required(code, 50, nameof(code));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new Stocktake { BranchId = branchId, StocktakeCode = code, Type = type, CreatedByUserId = actorId, CreatedAtUtc = createdAtUtc };
    }
    public void AddScopeLine(Guid productId, Guid? locationId, Guid unitId)
    {
        EnsureDraft();
        var line = StocktakeScopeLine.Create(productId, locationId, unitId, _scopeLines.Count + 1);
        if (_scopeLines.Any(x => x.ProductId == productId && x.WarehouseLocationId == locationId))
            throw new InvalidOperationException("A product/location cannot be duplicated in a stocktake scope.");
        _scopeLines.Add(line);
    }
    public void RequestFreeze(DateTime atUtc)
    {
        EnsureDraft(); if (_scopeLines.Count == 0) throw new InvalidOperationException("A stocktake requires at least one scope line.");
        Utc(atUtc, nameof(atUtc)); if (atUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        FreezeRequestedAtUtc = atUtc; Status = StocktakeStatus.Freezing;
    }
    public void ConfirmBranchFreeze(IReadOnlyDictionary<Guid, decimal> expectedQuantities, DateTime startedAtUtc)
    {
        if (Status != StocktakeStatus.Freezing) throw new InvalidOperationException("Stocktake is not waiting for Branch freeze acknowledgement.");
        ArgumentNullException.ThrowIfNull(expectedQuantities); Utc(startedAtUtc, nameof(startedAtUtc));
        if (startedAtUtc < FreezeRequestedAtUtc) throw new ArgumentOutOfRangeException(nameof(startedAtUtc));
        if (expectedQuantities.Count != _scopeLines.Count || _scopeLines.Any(line => !expectedQuantities.ContainsKey(line.Id)))
            throw new ArgumentException("Freeze evidence must contain exactly one quantity for every scope line.", nameof(expectedQuantities));
        if (expectedQuantities.Values.Any(quantity => quantity < 0))
            throw new ArgumentOutOfRangeException(nameof(expectedQuantities), "Expected quantities cannot be negative.");
        foreach (var line in _scopeLines) line.CaptureExpectedQuantity(expectedQuantities[line.Id]);
        StartedAtUtc = startedAtUtc; Status = StocktakeStatus.Counting;
    }
    public void BeginRecount() { if (Status != StocktakeStatus.Counting) throw new InvalidOperationException("Only a counting stocktake can enter recount."); Status = StocktakeStatus.Recount; }
    public void BeginInvestigation() { if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Recount)) throw new InvalidOperationException("Stocktake cannot enter investigation from its current state."); Status = StocktakeStatus.Investigation; }
    public void AwaitClosure() { if (Status is not (StocktakeStatus.Counting or StocktakeStatus.Recount or StocktakeStatus.Investigation)) throw new InvalidOperationException("Stocktake is not ready for closure."); Status = StocktakeStatus.AwaitingClosure; }
    public void Close(DateTime closedAtUtc)
    {
        if (Status != StocktakeStatus.AwaitingClosure) throw new InvalidOperationException("Only a stocktake awaiting closure can be closed.");
        Utc(closedAtUtc, nameof(closedAtUtc)); if (closedAtUtc < StartedAtUtc) throw new ArgumentOutOfRangeException(nameof(closedAtUtc));
        ClosedAtUtc = closedAtUtc; Status = StocktakeStatus.Closed;
    }
    public void Cancel(DateTime cancelledAtUtc, string reason)
    {
        if (Status is StocktakeStatus.Closed or StocktakeStatus.Cancelled) throw new InvalidOperationException("A terminal stocktake cannot be cancelled.");
        Utc(cancelledAtUtc, nameof(cancelledAtUtc)); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > 1000) throw new ArgumentOutOfRangeException(nameof(reason));
        CancelledAtUtc = cancelledAtUtc; CancellationReason = reason; Status = StocktakeStatus.Cancelled;
    }
    private void EnsureDraft() { if (Status != StocktakeStatus.Draft) throw new InvalidOperationException("Stocktake scope is immutable after freeze is requested."); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
