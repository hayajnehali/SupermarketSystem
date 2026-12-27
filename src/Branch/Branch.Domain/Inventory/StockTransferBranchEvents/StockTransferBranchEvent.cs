using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StockTransferBranchEvents;

/// <summary>
/// أنواع الوقائع التي يرسلها الفرع في دورة تحويل المخزون.
/// </summary>
public enum StockTransferBranchEventType : byte { DispatchAuthorized = 1, Dispatched = 2, ReceiptAuthorized = 3, Received = 4, DifferenceRecorded = 5 }

/// <summary>
/// جذر واقعة تحويل فرعية غير قابلة للتكرار لمزامنة المصدر أو الوجهة.
/// </summary>
public sealed class StockTransferBranchEvent : AggregateRoot
{
    private StockTransferBranchEvent() { }
    public Guid StockTransferId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid SourceRecordId { get; private set; }
    public StockTransferBranchEventType Type { get; private set; }
    public Guid ActorEmployeeId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public string? Reason { get; private set; }
    public string? Payload { get; private set; }
    public static StockTransferBranchEvent Record(Guid transferId, Guid branchId, Guid sourceRecordId, StockTransferBranchEventType type, Guid employeeId, DateTime atUtc, Guid operationId, string? reason, string? payload)
    { if (transferId == Guid.Empty || branchId == Guid.Empty || sourceRecordId == Guid.Empty || employeeId == Guid.Empty || operationId == Guid.Empty) throw new ArgumentException("Transfer, branch, record, employee and operation identities are required."); if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type)); if (atUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(atUtc)); if (reason?.Length > 1000 || payload?.Length > 4000) throw new ArgumentOutOfRangeException(nameof(payload)); if (payload is not null) { using var json = System.Text.Json.JsonDocument.Parse(payload); if (json.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object) throw new ArgumentException("Payload must be a JSON object.", nameof(payload)); } return new() { StockTransferId = transferId, BranchId = branchId, SourceRecordId = sourceRecordId, Type = type, ActorEmployeeId = employeeId, OccurredAtUtc = atUtc, OperationId = operationId, Reason = reason, Payload = payload }; }
}
