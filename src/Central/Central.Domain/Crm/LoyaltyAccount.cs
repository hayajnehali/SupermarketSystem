using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Crm;

public enum LoyaltyAccountStatus : byte { Active = 1, Suspended = 2, Closed = 3 }
public enum LoyaltyTransactionType : byte { Earn = 1, Redeem = 2, Expire = 3, EarnReversal = 4, RedeemReversal = 5, Adjustment = 6 }
public enum LoyaltySourceType : byte { PosInvoice = 1, OnlineOrder = 2, SalesReturn = 3, Expiry = 4, CentralAdjustment = 5 }
public enum LoyaltyAllocationType : byte { Redeem = 1, Restore = 2, Reverse = 3 }
public enum LoyaltyPointLotStatus : byte { Active = 1, PartiallyConsumed = 2, Exhausted = 3, Expired = 4, Reversed = 5 }

/// <summary>
/// دفعة نقاط مكتسبة؛ رصيدها المتبقي حالة تشغيلية مشتقة من دفتر النقاط وتخصيصاته.
/// </summary>
public sealed class LoyaltyPointLot : EntityBase
{
    private LoyaltyPointLot() { }
    public Guid EarnTransactionId { get; private set; }
    public Guid LoyaltyAccountId { get; private set; }
    public decimal EarnedPoints { get; private set; }
    public decimal RemainingPoints { get; private set; }
    public DateTime EarnedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public LoyaltyPointLotStatus LotStatus { get; private set; } = LoyaltyPointLotStatus.Active;
    internal static LoyaltyPointLot Create(Guid earnTransactionId, Guid accountId, decimal points, DateTime earnedAtUtc, DateTime expiresAtUtc)
    {
        if (earnTransactionId == Guid.Empty || accountId == Guid.Empty) throw new ArgumentException("Earn transaction and account identities are required.");
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        Utc(earnedAtUtc, nameof(earnedAtUtc)); Utc(expiresAtUtc, nameof(expiresAtUtc));
        if (expiresAtUtc <= earnedAtUtc) throw new ArgumentOutOfRangeException(nameof(expiresAtUtc));
        return new LoyaltyPointLot { EarnTransactionId = earnTransactionId, LoyaltyAccountId = accountId, EarnedPoints = points,
            RemainingPoints = points, EarnedAtUtc = earnedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }
    internal void Allocate(decimal points)
    {
        if (points <= 0 || points > RemainingPoints) throw new ArgumentOutOfRangeException(nameof(points));
        RemainingPoints -= points;
        LotStatus = RemainingPoints == 0 ? LoyaltyPointLotStatus.Exhausted : LoyaltyPointLotStatus.PartiallyConsumed;
    }
    internal void Expire(decimal points, DateTime atUtc)
    {
        if (atUtc < ExpiresAtUtc || points != RemainingPoints || points <= 0) throw new InvalidOperationException("Only the remaining points of an expired lot can be expired.");
        RemainingPoints = 0; LotStatus = LoyaltyPointLotStatus.Expired;
    }
    internal void Reverse(decimal points)
    {
        if (points <= 0 || points > RemainingPoints) throw new ArgumentOutOfRangeException(nameof(points));
        RemainingPoints -= points;
        LotStatus = RemainingPoints == 0 ? LoyaltyPointLotStatus.Reversed : LoyaltyPointLotStatus.PartiallyConsumed;
    }
    internal void Restore(decimal points)
    {
        if (points <= 0 || RemainingPoints + points > EarnedPoints || LotStatus is LoyaltyPointLotStatus.Expired or LoyaltyPointLotStatus.Reversed)
            throw new InvalidOperationException("Points cannot be restored to this lot.");
        RemainingPoints += points;
        LotStatus = RemainingPoints == EarnedPoints ? LoyaltyPointLotStatus.Active : LoyaltyPointLotStatus.PartiallyConsumed;
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// تخصيص غير قابل للتعديل يربط حركة الاسترداد بدفعة من الحساب نفسه.
/// </summary>
public sealed class LoyaltyPointLotAllocation : EntityBase
{
    private LoyaltyPointLotAllocation() { }
    public Guid LoyaltyPointTransactionId { get; private set; }
    public Guid LoyaltyPointLotId { get; private set; }
    public Guid LoyaltyAccountId { get; private set; }
    public LoyaltyAllocationType AllocationType { get; private set; }
    public decimal AllocatedPoints { get; private set; }
    public DateTime AllocatedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    internal static LoyaltyPointLotAllocation Create(Guid transactionId, Guid lotId, Guid accountId, LoyaltyAllocationType type,
        decimal points, DateTime atUtc, Guid operationId)
    {
        if (transactionId == Guid.Empty || lotId == Guid.Empty || accountId == Guid.Empty || operationId == Guid.Empty)
            throw new ArgumentException("Transaction, lot, account and operation identities are required.");
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        return new LoyaltyPointLotAllocation { LoyaltyPointTransactionId = transactionId, LoyaltyPointLotId = lotId,
            LoyaltyAccountId = accountId, AllocationType = type, AllocatedPoints = points, AllocatedAtUtc = atUtc, OperationId = operationId };
    }
}

/// <summary>
/// حركة دفتر نقاط append-only بقيمة موقعة ومصدر ونوع وقاعدة ولاء ثابتة وقت الترحيل.
/// </summary>
public sealed class LoyaltyPointTransaction : EntityBase
{
    private LoyaltyPointTransaction() { }
    public Guid LoyaltyAccountId { get; private set; }
    public LoyaltyTransactionType TransactionType { get; private set; }
    public decimal PointsDelta { get; private set; }
    public decimal? MonetaryValue { get; private set; }
    public LoyaltySourceType SourceType { get; private set; }
    public Guid SourceTransactionId { get; private set; }
    public long RuleVersion { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public string? Reason { get; private set; }
    internal static LoyaltyPointTransaction Create(Guid accountId, LoyaltyTransactionType type, decimal pointsDelta,
        decimal? monetaryValue, LoyaltySourceType sourceType, Guid sourceId, long ruleVersion, DateTime atUtc, Guid operationId, string? reason = null)
    {
        if (accountId == Guid.Empty || sourceId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Account, source and operation identities are required.");
        if (!Enum.IsDefined(type) || !Enum.IsDefined(sourceType)) throw new ArgumentOutOfRangeException(nameof(type));
        if (pointsDelta == 0 || ((type is LoyaltyTransactionType.Earn or LoyaltyTransactionType.RedeemReversal) && pointsDelta < 0) ||
            ((type is LoyaltyTransactionType.Redeem or LoyaltyTransactionType.Expire or LoyaltyTransactionType.EarnReversal) && pointsDelta > 0))
            throw new ArgumentOutOfRangeException(nameof(pointsDelta), "PointsDelta sign must match the transaction type.");
        if (monetaryValue < 0) throw new ArgumentOutOfRangeException(nameof(monetaryValue));
        if (ruleVersion <= 0) throw new ArgumentOutOfRangeException(nameof(ruleVersion));
        if (!Enum.IsDefined(sourceType)) throw new ArgumentOutOfRangeException(nameof(sourceType));
        if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc));
        if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        if ((type is LoyaltyTransactionType.Adjustment or LoyaltyTransactionType.EarnReversal or LoyaltyTransactionType.RedeemReversal) &&
            string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Adjustment and reversal transactions require a reason.", nameof(reason));
        return new LoyaltyPointTransaction { LoyaltyAccountId = accountId, TransactionType = type, PointsDelta = pointsDelta,
            MonetaryValue = monetaryValue, SourceType = sourceType, SourceTransactionId = sourceId, RuleVersion = ruleVersion,
            OccurredAtUtc = atUtc, OperationId = operationId, Reason = reason };
    }
}

/// <summary>
/// جذر حساب الولاء المركزي؛ الرصيد مشتق من دفعات النقاط ودفتر الحركات ولا يملك رصيداً قابلاً للتعيين.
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
    public void Earn(decimal points, LoyaltySourceType sourceType, Guid sourceTransactionId, long ruleVersion,
        DateTime earnedAtUtc, DateTime expiresAtUtc, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Identity(sourceTransactionId, nameof(sourceTransactionId)); Utc(earnedAtUtc, nameof(earnedAtUtc));
        if (earnedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(earnedAtUtc));
        if (sourceType is not (LoyaltySourceType.PosInvoice or LoyaltySourceType.OnlineOrder))
            throw new ArgumentOutOfRangeException(nameof(sourceType), "Earn events require a completed sale or approved sales-return source.");
        var transaction = LoyaltyPointTransaction.Create(Id, LoyaltyTransactionType.Earn, points, null, sourceType,
            sourceTransactionId, ruleVersion, earnedAtUtc, operationId);
        var lot = LoyaltyPointLot.Create(transaction.Id, Id, points, earnedAtUtc, expiresAtUtc);
        _transactions.Add(transaction); _lots.Add(lot);
    }
    public void Redeem(decimal points, Guid sourceOrderId, long ruleVersion, decimal? monetaryValue,
        IReadOnlyDictionary<Guid, decimal> lotAllocations, DateTime redeemedAtUtc, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Identity(sourceOrderId, nameof(sourceOrderId)); Utc(redeemedAtUtc, nameof(redeemedAtUtc));
        if (points <= 0 || points > AvailablePoints) throw new ArgumentOutOfRangeException(nameof(points));
        ArgumentNullException.ThrowIfNull(lotAllocations);
        if (lotAllocations.Count == 0 || lotAllocations.Values.Any(x => x <= 0) || lotAllocations.Values.Sum() != points)
            throw new ArgumentException("Lot allocations must be positive and total exactly to redeemed points.", nameof(lotAllocations));
        var selected = new List<(LoyaltyPointLot Lot, decimal Points)>();
        foreach (var allocation in lotAllocations)
        {
            var lot = _lots.SingleOrDefault(x => x.Id == allocation.Key) ?? throw new InvalidOperationException("Allocated lot does not belong to this account.");
            if (redeemedAtUtc >= lot.ExpiresAtUtc || lot.LotStatus is LoyaltyPointLotStatus.Expired or LoyaltyPointLotStatus.Exhausted or LoyaltyPointLotStatus.Reversed)
                throw new InvalidOperationException("Expired or exhausted points cannot be redeemed.");
            if (allocation.Value > lot.RemainingPoints) throw new InvalidOperationException("Allocation exceeds the remaining points in its lot.");
            selected.Add((lot, allocation.Value));
        }
        var transaction = LoyaltyPointTransaction.Create(Id, LoyaltyTransactionType.Redeem, -points, monetaryValue,
            LoyaltySourceType.OnlineOrder, sourceOrderId, ruleVersion, redeemedAtUtc, operationId);
        var records = selected.Select(x => LoyaltyPointLotAllocation.Create(transaction.Id, x.Lot.Id, Id,
            LoyaltyAllocationType.Redeem, x.Points, redeemedAtUtc, operationId)).ToArray();
        foreach (var item in selected) item.Lot.Allocate(item.Points);
        _transactions.Add(transaction); _allocations.AddRange(records);
    }
    public void ReverseEarn(decimal points, Guid sourceReturnId, long ruleVersion, string reason,
        IReadOnlyDictionary<Guid, decimal> lotAllocations, DateTime reversedAtUtc, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Identity(sourceReturnId, nameof(sourceReturnId)); Utc(reversedAtUtc, nameof(reversedAtUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (points <= 0 || points > AvailablePoints) throw new ArgumentOutOfRangeException(nameof(points));
        ArgumentNullException.ThrowIfNull(lotAllocations);
        if (lotAllocations.Count == 0 || lotAllocations.Values.Any(x => x <= 0) || lotAllocations.Values.Sum() != points)
            throw new ArgumentException("Earn reversal allocations must be positive and total exactly to reversed points.", nameof(lotAllocations));
        var selected = new List<(LoyaltyPointLot Lot, decimal Points)>();
        foreach (var allocation in lotAllocations)
        {
            var lot = _lots.SingleOrDefault(x => x.Id == allocation.Key) ?? throw new InvalidOperationException("Allocated lot does not belong to this account.");
            if (reversedAtUtc >= lot.ExpiresAtUtc || allocation.Value > lot.RemainingPoints)
                throw new InvalidOperationException("Only unexpired, unspent points can be reversed from an earned lot.");
            selected.Add((lot, allocation.Value));
        }
        var transaction = LoyaltyPointTransaction.Create(Id, LoyaltyTransactionType.EarnReversal, -points, null,
            LoyaltySourceType.SalesReturn, sourceReturnId, ruleVersion, reversedAtUtc, operationId, reason);
        var records = selected.Select(x => LoyaltyPointLotAllocation.Create(transaction.Id, x.Lot.Id, Id,
            LoyaltyAllocationType.Reverse, x.Points, reversedAtUtc, operationId)).ToArray();
        foreach (var item in selected) item.Lot.Reverse(item.Points);
        _transactions.Add(transaction); _allocations.AddRange(records);
    }
    public void RestoreRedeemedPoints(decimal points, Guid sourceReturnId, long ruleVersion, string reason,
        IReadOnlyDictionary<Guid, decimal> lotAllocations, DateTime restoredAtUtc, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Identity(sourceReturnId, nameof(sourceReturnId)); Utc(restoredAtUtc, nameof(restoredAtUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); ArgumentNullException.ThrowIfNull(lotAllocations);
        if (points <= 0 || lotAllocations.Count == 0 || lotAllocations.Values.Any(x => x <= 0) || lotAllocations.Values.Sum() != points)
            throw new ArgumentException("Restore allocations must be positive and total exactly to restored points.", nameof(lotAllocations));
        var selected = new List<(LoyaltyPointLot Lot, decimal Points)>();
        foreach (var allocation in lotAllocations)
        {
            var lot = _lots.SingleOrDefault(x => x.Id == allocation.Key) ?? throw new InvalidOperationException("Allocated lot does not belong to this account.");
            if (restoredAtUtc >= lot.ExpiresAtUtc || lot.RemainingPoints + allocation.Value > lot.EarnedPoints)
                throw new InvalidOperationException("Points can only be restored to their original unexpired lot capacity.");
            selected.Add((lot, allocation.Value));
        }
        var transaction = LoyaltyPointTransaction.Create(Id, LoyaltyTransactionType.RedeemReversal, points, null,
            LoyaltySourceType.SalesReturn, sourceReturnId, ruleVersion, restoredAtUtc, operationId, reason);
        var records = selected.Select(x => LoyaltyPointLotAllocation.Create(transaction.Id, x.Lot.Id, Id,
            LoyaltyAllocationType.Restore, x.Points, restoredAtUtc, operationId)).ToArray();
        foreach (var item in selected) item.Lot.Restore(item.Points);
        _transactions.Add(transaction); _allocations.AddRange(records);
    }
    public void ExpireLot(Guid lotId, DateTime expiredAtUtc, long ruleVersion, Guid operationId)
    {
        EnsureActive(); EnsureNewOperation(operationId); Utc(expiredAtUtc, nameof(expiredAtUtc));
        var lot = _lots.SingleOrDefault(x => x.Id == lotId) ?? throw new InvalidOperationException("Lot does not belong to this account.");
        if (expiredAtUtc < lot.ExpiresAtUtc || lot.RemainingPoints <= 0) throw new InvalidOperationException("Lot is not eligible for expiry.");
        var points = lot.RemainingPoints;
        var transaction = LoyaltyPointTransaction.Create(Id, LoyaltyTransactionType.Expire, -points, null,
            LoyaltySourceType.Expiry, lot.Id, ruleVersion, expiredAtUtc, operationId);
        lot.Expire(points, expiredAtUtc); _transactions.Add(transaction);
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
