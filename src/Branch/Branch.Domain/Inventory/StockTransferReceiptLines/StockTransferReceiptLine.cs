using Branch.Domain.Inventory.InventoryMovements;
using Branch.Domain.Inventory.InventoryBatches;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.StockTransferReceiptLines;

/// <summary>
/// يمثل قسط استلام فعلياً واحداً لسطر تحويل مركزي؛ يربط تفويض الاستلام بدفعة مستقلة وحركة واردة وخط الحركة المقابل دون تعديل كمية الدفعة الأصلية لاحقاً.
/// </summary>
public sealed class StockTransferReceiptLine : AggregateRoot
{
    private StockTransferReceiptLine()
    {
    }

    public Guid StockTransferId { get; private set; }
    public Guid StockTransferLineId { get; private set; }
    public Guid ReceiptAuthorizationId { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public Guid? InventoryBatchId { get; private set; }
    public Guid? InventoryMovementId { get; private set; }
    public Guid? InventoryMovementLineId { get; private set; }
    public Guid ReceivedByEmployeeId { get; private set; }
    public DateTime ReceivedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public bool IsCompleted => InventoryBatchId is not null
        && InventoryMovementId is not null
        && InventoryMovementLineId is not null;

    /// <summary>
    /// ينشئ هوية قسط الاستلام بعد التحقق من تفويض Central والكمية والموظف وهوية العملية؛ تُستخدم الهوية لإنشاء الدفعة المرتبطة بهذا القسط.
    /// </summary>
    public static StockTransferReceiptLine CreatePending(
        Guid stockTransferId,
        Guid stockTransferLineId,
        Guid receiptAuthorizationId,
        decimal receivedQuantity,
        Guid receivedByEmployeeId,
        DateTime receivedAtUtc,
        Guid operationId)
    {
        EnsureIdentity(stockTransferId, nameof(stockTransferId));
        EnsureIdentity(stockTransferLineId, nameof(stockTransferLineId));
        EnsureIdentity(receiptAuthorizationId, nameof(receiptAuthorizationId));
        EnsureIdentity(receivedByEmployeeId, nameof(receivedByEmployeeId));
        EnsureIdentity(operationId, nameof(operationId));

        if (receivedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(receivedQuantity), "Received quantity must be positive.");
        EnsureUtc(receivedAtUtc, nameof(receivedAtUtc));

        return new StockTransferReceiptLine
        {
            StockTransferId = stockTransferId,
            StockTransferLineId = stockTransferLineId,
            ReceiptAuthorizationId = receiptAuthorizationId,
            ReceivedQuantity = receivedQuantity,
            ReceivedByEmployeeId = receivedByEmployeeId,
            ReceivedAtUtc = receivedAtUtc,
            OperationId = operationId
        };
    }

    /// <summary>
    /// يربط قسط الاستلام بدفعة ذات OriginalQuantity مساوية للقسط وبحركة BranchTransferIn وخطها الفعلي؛ لا يكتمل القسط دون تطابق جميع المراجع والكميات.
    /// </summary>
    public void Complete(
        InventoryBatch batch,
        InventoryMovement movement,
        InventoryMovementLine movementLine)
    {
        if (IsCompleted)
            throw new InvalidOperationException("A transfer receipt installment can be completed only once.");

        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(movementLine);

        if (batch.SourceStockTransferLineId != StockTransferLineId
            || batch.SourceStockTransferReceiptLineId != Id)
            throw new InvalidOperationException("The destination batch must preserve this transfer line and receipt installment identity.");

        if (batch.OriginalQuantity != ReceivedQuantity)
            throw new InvalidOperationException("The destination batch OriginalQuantity must equal this receipt installment quantity.");

        if (movement.Type != InventoryMovementType.BranchTransferIn
            || movement.SourceTransactionType != nameof(StockTransferReceiptLine)
            || movement.SourceTransactionId != Id
            || movement.OperationId != OperationId
            || movement.OccurredAtUtc != ReceivedAtUtc
            || movement.ActorEmployeeId != ReceivedByEmployeeId)
            throw new InvalidOperationException("The inventory movement must represent this exact authorized receipt operation.");

        if (movement.Lines.All(line => line.Id != movementLine.Id)
            || movementLine.InventoryBatchId != batch.Id
            || movementLine.Quantity != ReceivedQuantity
            || movementLine.SourceLocationId is not null
            || movementLine.DestinationLocationId is null)
            throw new InvalidOperationException("The movement line must post this receipt quantity into the destination batch and location.");

        InventoryBatchId = batch.Id;
        InventoryMovementId = movement.Id;
        InventoryMovementLineId = movementLine.Id;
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
