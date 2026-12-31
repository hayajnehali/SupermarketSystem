using Supermarket.Domain.Shared.Entities;

namespace Central.Domain.Payments.PaymentReconciliations;

/// <summary>
/// حالات مطابقة تسوية مزود الدفع.
/// </summary>
public enum PaymentReconciliationStatus : byte { Imported = 1, Matching = 2, Matched = 3, Difference = 4, Reviewed = 5, Closed = 6 }
/// <summary>
/// نتيجة مطابقة حركة دفع مع بيان المزود.
/// </summary>
public enum PaymentReconciliationMatchStatus : byte { Matched = 1, MissingInSystem = 2, MissingInProvider = 3, AmountMismatch = 4, Duplicate = 5 }
/// <summary>
/// حالة معالجة فرق سطر التسوية.
/// </summary>
public enum PaymentReconciliationResolutionStatus : byte { Open = 1, Resolved = 2, AcceptedDifference = 3 }

/// <summary>
/// سطر حركة مستورد محفوظ ضمن مطابقة تسوية واحدة.
/// </summary>
public sealed class PaymentReconciliationLine : EntityBase
{
    private PaymentReconciliationLine() { }
    public Guid? PaymentTransactionId { get; private set; }
    public string? ProviderTransactionReference { get; private set; }
    public decimal ProviderAmount { get; private set; }
    public decimal? SystemAmount { get; private set; }
    public decimal DifferenceAmount { get; private set; }
    public PaymentReconciliationMatchStatus MatchStatus { get; private set; }
    public PaymentReconciliationResolutionStatus ResolutionStatus { get; private set; }
    internal static PaymentReconciliationLine Create(Guid? transactionId, string? reference, decimal providerAmount, decimal? systemAmount, PaymentReconciliationMatchStatus status)
    { if (transactionId == Guid.Empty) throw new ArgumentException("Optional transaction identity cannot be empty.", nameof(transactionId)); if (providerAmount < 0 || systemAmount < 0) throw new ArgumentOutOfRangeException(nameof(providerAmount)); if (reference?.Length > 150) throw new ArgumentOutOfRangeException(nameof(reference)); if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status)); if (status == PaymentReconciliationMatchStatus.Matched && (!transactionId.HasValue || !systemAmount.HasValue || providerAmount != systemAmount)) throw new ArgumentException("Matched amounts and transaction must agree.", nameof(status)); if (status == PaymentReconciliationMatchStatus.MissingInSystem && (transactionId.HasValue || systemAmount.HasValue)) throw new ArgumentException("Missing system lines cannot identify an internal transaction.", nameof(transactionId)); if (status == PaymentReconciliationMatchStatus.MissingInProvider && !systemAmount.HasValue) throw new ArgumentException("Missing provider lines require a system amount.", nameof(systemAmount)); return new() { PaymentTransactionId = transactionId, ProviderTransactionReference = reference, ProviderAmount = providerAmount, SystemAmount = systemAmount, DifferenceAmount = providerAmount - (systemAmount ?? 0), MatchStatus = status, ResolutionStatus = status == PaymentReconciliationMatchStatus.Matched ? PaymentReconciliationResolutionStatus.Resolved : PaymentReconciliationResolutionStatus.Open }; }
    internal void Resolve(PaymentReconciliationResolutionStatus status, string notes) { if (ResolutionStatus != PaymentReconciliationResolutionStatus.Open) throw new InvalidOperationException("Reconciliation line is already resolved."); if (status is not (PaymentReconciliationResolutionStatus.Resolved or PaymentReconciliationResolutionStatus.AcceptedDifference)) throw new ArgumentOutOfRangeException(nameof(status)); ArgumentException.ThrowIfNullOrWhiteSpace(notes); if (notes.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes)); ResolutionStatus = status; }
}

/// <summary>
/// جذر تسوية مزود واحدة مع بيانات المصدر وسطور المطابقة والمراجعة.
/// </summary>
public sealed class PaymentReconciliation : AggregateRoot
{
    private readonly List<PaymentReconciliationLine> _lines = [];
    private PaymentReconciliation() { }
    public Guid ProviderAccountId { get; private set; }
    public string SettlementReference { get; private set; } = string.Empty;
    public string SourceReference { get; private set; } = string.Empty;
    public string SettlementTimeZoneId { get; private set; } = string.Empty;
    public byte[] SourcePayloadHash { get; private set; } = [];
    public DateOnly SettlementDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal ProviderTotalAmount { get; private set; }
    public decimal SystemTotalAmount { get; private set; }
    public decimal DifferenceAmount { get; private set; }
    public PaymentReconciliationStatus Status { get; private set; }
    public IReadOnlyCollection<PaymentReconciliationLine> Lines => _lines.AsReadOnly();
    public static PaymentReconciliation Import(Guid accountId, string reference, string sourceReference, ReadOnlySpan<byte> sourceHash, string timeZoneId, DateOnly settlementDate, string currency, decimal providerTotal, DateTime importedAtUtc)
    { if (accountId == Guid.Empty) throw new ArgumentException("Provider account identity is required.", nameof(accountId)); EnsureRequiredText(reference, 150, nameof(reference)); EnsureRequiredText(sourceReference, 500, nameof(sourceReference)); EnsureRequiredText(timeZoneId, 100, nameof(timeZoneId)); if (sourceHash.Length != 32) throw new ArgumentException("Source hash must be SHA-256.", nameof(sourceHash)); if (currency.Length != 3 || currency.Any(c => !char.IsAsciiLetter(c))) throw new ArgumentException("Currency must have three ASCII letters.", nameof(currency)); if (providerTotal < 0) throw new ArgumentOutOfRangeException(nameof(providerTotal)); EnsureUtc(importedAtUtc); return new() { ProviderAccountId = accountId, SettlementReference = reference, SourceReference = sourceReference, SettlementTimeZoneId = timeZoneId, SourcePayloadHash = sourceHash.ToArray(), SettlementDate = settlementDate, CurrencyCode = currency.ToUpperInvariant(), ProviderTotalAmount = providerTotal, Status = PaymentReconciliationStatus.Imported }; }
    public PaymentReconciliationLine AddLine(Guid? transactionId, string? reference, decimal providerAmount, decimal? systemAmount, PaymentReconciliationMatchStatus match)
    { if (Status is PaymentReconciliationStatus.Closed or PaymentReconciliationStatus.Reviewed) throw new InvalidOperationException("Final reconciliation cannot accept lines."); if (_lines.Any(x => x.ProviderTransactionReference == reference && reference is not null)) throw new InvalidOperationException("Provider transaction reference must be unique in a settlement."); var line = PaymentReconciliationLine.Create(transactionId, reference, providerAmount, systemAmount, match); _lines.Add(line); Recalculate(); Status = DifferenceAmount == 0 && _lines.All(x => x.ResolutionStatus != PaymentReconciliationResolutionStatus.Open) ? PaymentReconciliationStatus.Matched : PaymentReconciliationStatus.Difference; return line; }
    public void ResolveLine(Guid lineId, PaymentReconciliationResolutionStatus resolution, string notes)
    { var line = _lines.SingleOrDefault(x => x.Id == lineId) ?? throw new ArgumentException("Line does not belong to this reconciliation.", nameof(lineId)); line.Resolve(resolution, notes); Recalculate(); Status = _lines.All(x => x.ResolutionStatus != PaymentReconciliationResolutionStatus.Open) ? PaymentReconciliationStatus.Reviewed : PaymentReconciliationStatus.Difference; }
    public void Close() { if (Status is not (PaymentReconciliationStatus.Matched or PaymentReconciliationStatus.Reviewed)) throw new InvalidOperationException("Only a matched or reviewed reconciliation can close."); Status = PaymentReconciliationStatus.Closed; }
    private void Recalculate() { SystemTotalAmount = _lines.Sum(x => x.SystemAmount ?? 0); DifferenceAmount = ProviderTotalAmount - SystemTotalAmount; }
    private static void EnsureRequiredText(string s, int m, string n) { ArgumentException.ThrowIfNullOrWhiteSpace(s); if (s.Length > m) throw new ArgumentOutOfRangeException(n); }
    private static void EnsureUtc(DateTime t) { if (t.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(t)); }
}
