using Branch.Domain.Inventory.InventoryBatches;
using Branch.Domain.Inventory.Warehouses;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryMovements;

/// <summary>
/// يمثل حركة مخزنية غير قابلة للتعديل بعد إنشائها؛ يجمع بيانات المصدر والتشغيل وخطوط الأثر المخزني ضمن سجل تاريخي واحد.
/// </summary>
public sealed class InventoryMovement : AggregateRoot
{
    private readonly List<InventoryMovementLine> _lines = [];

    private InventoryMovement()
    {
    }

    public string MovementNumber { get; private set; } = string.Empty;
    public InventoryMovementType Type { get; private set; }
    public string SourceTransactionType { get; private set; } = string.Empty;
    public Guid SourceTransactionId { get; private set; }
    public Guid OperationId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
    public Guid ActorEmployeeId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public string? ReasonCode { get; private set; }
    public string? ReasonDescription { get; private set; }
    public Guid CorrelationId { get; private set; }
    public Guid? ReversesInventoryMovementId { get; private set; }
    public IReadOnlyCollection<InventoryMovementLine> Lines => _lines.AsReadOnly();

    /// <summary>
    /// ينشئ الحركة وخطوطها دفعة واحدة حتى لا يظهر سجل حركة ناقص أو قابل للتعديل بعد تسجيله.
    /// </summary>
    public static InventoryMovement Create(
        string movementNumber,
        InventoryMovementType type,
        string sourceTransactionType,
        Guid sourceTransactionId,
        Guid operationId,
        DateTime occurredAtUtc,
        DateTime recordedAtUtc,
        Guid actorEmployeeId,
        Guid correlationId,
        IEnumerable<InventoryMovementLineInput> lines,
        Guid? deviceId = null,
        string? reasonCode = null,
        string? reasonDescription = null,
        Guid? reversesInventoryMovementId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(movementNumber);
        if (movementNumber.Length > 50)
            throw new ArgumentOutOfRangeException(nameof(movementNumber));
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceTransactionType);
        if (sourceTransactionType.Length > 80)
            throw new ArgumentOutOfRangeException(nameof(sourceTransactionType));
        EnsureIdentity(sourceTransactionId, nameof(sourceTransactionId));
        EnsureIdentity(operationId, nameof(operationId));
        EnsureIdentity(actorEmployeeId, nameof(actorEmployeeId));
        EnsureIdentity(correlationId, nameof(correlationId));
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));
        EnsureUtc(recordedAtUtc, nameof(recordedAtUtc));
        if (deviceId == Guid.Empty)
            throw new ArgumentException("Device ID cannot be empty when provided.", nameof(deviceId));
        if (reasonCode is { Length: > 50 })
            throw new ArgumentOutOfRangeException(nameof(reasonCode));
        if (reasonDescription is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(reasonDescription));
        if (reversesInventoryMovementId == Guid.Empty)
            throw new ArgumentException("Original movement ID cannot be empty when provided.", nameof(reversesInventoryMovementId));
        if (type == InventoryMovementType.Reversal && reversesInventoryMovementId is null)
            throw new ArgumentException("A reversal must reference the original movement.", nameof(reversesInventoryMovementId));
        if (type != InventoryMovementType.Reversal && reversesInventoryMovementId is not null)
            throw new ArgumentException("Only a reversal can reference an original movement.", nameof(reversesInventoryMovementId));

        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.ToArray();
        if (inputs.Length == 0)
            throw new ArgumentException("A movement must contain at least one line.", nameof(lines));

        var movement = new InventoryMovement
        {
            MovementNumber = movementNumber,
            Type = type,
            SourceTransactionType = sourceTransactionType,
            SourceTransactionId = sourceTransactionId,
            OperationId = operationId,
            OccurredAtUtc = occurredAtUtc,
            RecordedAtUtc = recordedAtUtc,
            ActorEmployeeId = actorEmployeeId,
            DeviceId = deviceId,
            ReasonCode = reasonCode,
            ReasonDescription = reasonDescription,
            CorrelationId = correlationId,
            ReversesInventoryMovementId = reversesInventoryMovementId
        };

        movement._lines.AddRange(inputs.Select(input => InventoryMovementLine.Create(movement.Id, type, input)));
        return movement;
    }

    private static void EnsureIdentity(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Identifier cannot be empty.", parameterName);
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
    }
}

/// <summary>
/// يحمل الدفعة ومواقعها الفعلية لإنشاء خط حركة؛ تُستمد هوية المنتج والوحدة والتكلفة من الدفعة نفسها لمنع عدم التطابق.
/// </summary>
public sealed record InventoryMovementLineInput(
    InventoryBatch Batch,
    decimal Quantity,
    WarehouseLocation? SourceLocation = null,
    WarehouseLocation? DestinationLocation = null,
    Guid? SourceStocktakeVarianceDecisionAllocationId = null);

