using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Crm;

public enum LoyaltyAccountStatus : byte { Active = 1, Suspended = 2, Closed = 3 }
public enum LoyaltyTransactionType : byte { Earn = 1, Redeem = 2, Expire = 3, Adjust = 4, Reverse = 5 }
public enum LoyaltyAllocationType : byte { Redeem = 1, Expire = 2, Reverse = 3 }

/// <summary>
/// دفعة نقاط مكتسبة؛ الرصيد المتبقي مشتق من تخصيصات الدفعة ولا يُعدّل مباشرة من خارج الحساب.
/// </summary>
public sealed class LoyaltyPointLot : EntityBase
{
    private LoyaltyPointLot() { }
    public decimal EarnedPoints { get; private set; }
    public decimal RemainingPoints { get; private set; }
    public DateTime EarnedAtUtc { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }
    internal static LoyaltyPointLot Create(decimal points, DateTime earnedAtUtc, DateTime? expiresAtUtc)
    {
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        Utc(earnedAtUtc, nameof(earnedAtUtc));
        if (expiresAtUtc.HasValue) { Utc(expiresAtUtc.Value, nameof(expiresAtUtc)); if (expiresAtUtc <= earnedAtUtc) throw new ArgumentOutOfRangeException(nameof(expiresAtUtc)); }
        return new LoyaltyPointLot { EarnedPoints = points, RemainingPoints = points, EarnedAtUtc = earnedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }
    internal void Allocate(decimal points)
    {
        if (points <= 0 || points > RemainingPoints) throw new ArgumentOutOfRangeException(nameof(points));
        RemainingPoints -= points;
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// تخصيص غير قابل للتعديل يربط عملية النقاط بدفعة مكتسبة محددة ويحدد سبب استهلاكها.
/// </summary>
public sealed class LoyaltyPointLotAllocation : EntityBase
{
    private LoyaltyPointLotAllocation() { }
    public Guid LoyaltyPointTransactionId { get; private set; }
    public Guid LoyaltyPointLotId { get; private set; }
    public LoyaltyAllocationType AllocationType { get; private set; }
    public decimal AllocatedPoints { get; private set; }
    public DateTime AllocatedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    internal static LoyaltyPointLotAllocation Create(Guid transactionId, Guid lotId, LoyaltyAllocationType type, decimal points, DateTime atUtc, Guid operationId)
    {
        if (transactionId == Guid.Empty || lotId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Transaction, lot and operation identities are required.");
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new LoyaltyPointLotAllocation { LoyaltyPointTransactionId = transactionId, LoyaltyPointLotId = lotId,
            AllocationType = type, AllocatedPoints = points, AllocatedAtUtc = atUtc, OperationId = operationId };
    }
}

/// <summary>
/// حركة دفتر نقاط append-only؛ تمثل اكتساباً أو استرداداً أو انتهاءً ولا تسمح بتعديل تاريخ الرصيد.
/// </summary>
public sealed class LoyaltyPointTransaction : EntityBase
{
    private LoyaltyPointTransaction() { }
    public LoyaltyTransactionType TransactionType { get; private set; }
    public decimal Points { get; private set; }
    public Guid? SourceRecordId { get; private set; }
    public Guid? LoyaltyPointLotId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    internal static LoyaltyPointTransaction Create(LoyaltyTransactionType type, decimal points, Guid? sourceId, Guid? lotId, DateTime atUtc, Guid operationId)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        if (sourceId == Guid.Empty || lotId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Optional source/lot and operation identities must be valid.");
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new LoyaltyPointTransaction { TransactionType = type, Points = points, SourceRecordId = sourceId,
            LoyaltyPointLotId = lotId, OccurredAtUtc = atUtc, OperationId = operationId };
    }
}

/// <summary>
/// جذر حساب الولاء المركزي؛ الرصيد مشتق من دفعات النقاط وتخصيصاتها والدفتر غير القابل للتعديل.
/// </summary>
public sealed class LoyaltyAccount : AggregateRoot
{
    private readonly List<LoyaltyPointLot> _lots = [];
    private readonly List<LoyaltyPointTransaction> _transactions = [];
    private readonly List<LoyaltyPointLotAllocation> _allocations = [];
    private LoyaltyAccount() { }
    public Guid CustomerId { get; private set; }
    public Guid LoyaltyProgramRuleId { get; private set; }
    public LoyaltyAccountStatus Status { get; private set; } = LoyaltyAccountStatus.Active;
    public DateTime CreatedAtUtc { get; private set; }
    public decimal AvailablePoints => _lots.Sum(x => x.RemainingPoints);
    public IReadOnlyCollection<LoyaltyPointLot> Lots => _lots.AsReadOnly();
    public IReadOnlyCollection<LoyaltyPointTransaction> Transactions => _transactions.AsReadOnly();
    public IReadOnlyCollection<LoyaltyPointLotAllocation> Allocations => _allocations.AsReadOnly();

    public static LoyaltyAccount Create(Guid customerId, Guid programRuleId, DateTime createdAtUtc)
    {
        Identity(customerId, nameof(customerId)); Identity(programRuleId, nameof(programRuleId)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new LoyaltyAccount { CustomerId = customerId, LoyaltyProgramRuleId = programRuleId, CreatedAtUtc = createdAtUtc };
    }
    public void Earn(decimal points, Guid sourceRecordId, DateTime earnedAtUtc, DateTime? expiresAtUtc, Guid operationId)
    {
        EnsureActive(); Identity(sourceRecordId, nameof(sourceRecordId)); EnsureNewOperation(operationId); Utc(earnedAtUtc, nameof(earnedAtUtc));
        if (earnedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(earnedAtUtc));
        var lot = LoyaltyPointLot.Create(points, earnedAtUtc, expiresAtUtc);
        var transaction = LoyaltyPointTransaction.Create(LoyaltyTransactionType.Earn, points, sourceRecordId, lot.Id, earnedAtUtc, operationId);
        _lots.Add(lot); _transactions.Add(transaction);
    }
    public void Redeem(decimal points, Guid sourceRecordId, IReadOnlyDictionary<Guid, decimal> lotAllocations, DateTime redeemedAtUtc, Guid operationId)
    {
        EnsureActive(); Identity(sourceRecordId, nameof(sourceRecordId)); EnsureNewOperation(operationId); Utc(redeemedAtUtc, nameof(redeemedAtUtc));
        if (points <= 0 || points > AvailablePoints) throw new ArgumentOutOfRangeException(nameof(points));
        ArgumentNullException.ThrowIfNull(lotAllocations);
        if (lotAllocations.Count == 0 || lotAllocations.Values.Any(x => x <= 0) || lotAllocations.Values.Sum() != points)
            throw new ArgumentException("Lot allocations must be positive and total exactly to redeemed points.", nameof(lotAllocations));
        var selected = new List<(LoyaltyPointLot Lot, decimal Points)>();
        foreach (var allocation in lotAllocations)
        {
            var lot = _lots.SingleOrDefault(x => x.Id == allocation.Key) ?? throw new InvalidOperationException("Allocated lot does not belong to this account.");
            if (lot.ExpiresAtUtc.HasValue && redeemedAtUtc >= lot.ExpiresAtUtc.Value) throw new InvalidOperationException("Expired points cannot be redeemed.");
            if (allocation.Value > lot.RemainingPoints) throw new InvalidOperationException("Allocation exceeds the remaining points in its lot.");
            selected.Add((lot, allocation.Value));
        }
        var transaction = LoyaltyPointTransaction.Create(LoyaltyTransactionType.Redeem, points, sourceRecordId, null, redeemedAtUtc, operationId);
        var records = selected.Select(x => LoyaltyPointLotAllocation.Create(transaction.Id, x.Lot.Id, LoyaltyAllocationType.Redeem, x.Points, redeemedAtUtc, operationId)).ToArray();
        foreach (var item in selected) item.Lot.Allocate(item.Points);
        _transactions.Add(transaction); _allocations.AddRange(records);
    }
    public void ExpireLot(Guid lotId, DateTime expiredAtUtc, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Utc(expiredAtUtc, nameof(expiredAtUtc));
        var lot = _lots.SingleOrDefault(x => x.Id == lotId) ?? throw new InvalidOperationException("Lot does not belong to this account.");
        if (!lot.ExpiresAtUtc.HasValue || expiredAtUtc < lot.ExpiresAtUtc.Value) throw new InvalidOperationException("A lot cannot expire before its expiry timestamp.");
        if (lot.RemainingPoints <= 0) throw new InvalidOperationException("Lot has no remaining points to expire.");
        var points = lot.RemainingPoints;
        var transaction = LoyaltyPointTransaction.Create(LoyaltyTransactionType.Expire, points, null, lot.Id, expiredAtUtc, operationId);
        var allocation = LoyaltyPointLotAllocation.Create(transaction.Id, lot.Id, LoyaltyAllocationType.Expire, points, expiredAtUtc, operationId);
        lot.Allocate(points); _transactions.Add(transaction); _allocations.Add(allocation);
    }
    public void Suspend()
    {
        if (Status != LoyaltyAccountStatus.Active) throw new InvalidOperationException("Only an active loyalty account can be suspended.");
        Status = LoyaltyAccountStatus.Suspended;
    }
    public void Reactivate()
    {
        if (Status != LoyaltyAccountStatus.Suspended) throw new InvalidOperationException("Only a suspended loyalty account can be reactivated.");
        Status = LoyaltyAccountStatus.Active;
    }
    public void Close()
    {
        if (Status != LoyaltyAccountStatus.Active || AvailablePoints != 0) throw new InvalidOperationException("A loyalty account can close only when active with zero available points.");
        Status = LoyaltyAccountStatus.Closed;
    }
    private void EnsureActive() { if (Status != LoyaltyAccountStatus.Active) throw new InvalidOperationException("Loyalty account is not active."); }
    private void EnsureNewOperation(Guid operationId)
    {
        Identity(operationId, nameof(operationId));
        if (_transactions.Any(x => x.OperationId == operationId)) throw new InvalidOperationException("Loyalty operation identity has already been processed.");
    }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
