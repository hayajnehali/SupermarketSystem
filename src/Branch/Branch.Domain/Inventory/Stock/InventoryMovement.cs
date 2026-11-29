using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.Stock;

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
        string? reasonDescription = null)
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
            CorrelationId = correlationId
        };

        movement._lines.AddRange(inputs.Select(input => InventoryMovementLine.Create(type, input)));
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
/// يحمل بيانات إنشاء خط حركة مخزنية قبل ضمه إلى الحركة غير القابلة للتعديل.
/// </summary>
public sealed record InventoryMovementLineInput(
    Guid ProductId,
    Guid ProductUnitId,
    Guid InventoryBatchId,
    decimal Quantity,
    decimal UnitCostSnapshot,
    Guid? SourceLocationId = null,
    Guid? DestinationLocationId = null);

/// <summary>
/// يمثل سطراً تاريخياً تابعاً لحركة مخزنية، ويحتفظ بالدفعة والتكلفة الفعلية والموقعين عند الحاجة.
/// </summary>
public sealed class InventoryMovementLine : EntityBase
{
    private InventoryMovementLine()
    {
    }

    public Guid ProductId { get; private set; }
    public Guid ProductUnitId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public Guid? SourceLocationId { get; private set; }
    public Guid? DestinationLocationId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal LineValue { get; private set; }

    internal static InventoryMovementLine Create(InventoryMovementType movementType, InventoryMovementLineInput input)
    {
        if (input.ProductId == Guid.Empty || input.ProductUnitId == Guid.Empty || input.InventoryBatchId == Guid.Empty)
            throw new ArgumentException("Product, unit and batch identifiers are required.");
        if (input.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Movement quantity must be positive.");
        if (input.UnitCostSnapshot < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Unit cost cannot be negative.");
        if (input.SourceLocationId == Guid.Empty || input.DestinationLocationId == Guid.Empty)
            throw new ArgumentException("Location identifiers cannot be empty when provided.", nameof(input));

        if (movementType is InventoryMovementType.Receipt or InventoryMovementType.BranchTransferIn
            && input.DestinationLocationId is null)
            throw new ArgumentException("This movement type requires a destination location.", nameof(input));

        if (movementType is InventoryMovementType.SaleIssue or InventoryMovementType.BranchTransferOut or InventoryMovementType.Disposal
            && input.SourceLocationId is null)
            throw new ArgumentException("This movement type requires a source location.", nameof(input));

        if (movementType == InventoryMovementType.LocationTransfer
            && (input.SourceLocationId is null || input.DestinationLocationId is null))
            throw new ArgumentException("A location transfer requires both source and destination locations.", nameof(input));

        return new InventoryMovementLine
        {
            ProductId = input.ProductId,
            ProductUnitId = input.ProductUnitId,
            InventoryBatchId = input.InventoryBatchId,
            SourceLocationId = input.SourceLocationId,
            DestinationLocationId = input.DestinationLocationId,
            Quantity = input.Quantity,
            UnitCostSnapshot = input.UnitCostSnapshot,
            LineValue = checked(input.Quantity * input.UnitCostSnapshot)
        };
    }
}
