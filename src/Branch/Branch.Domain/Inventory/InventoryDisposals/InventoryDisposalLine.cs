using Branch.Domain.Inventory.InventoryDisposalRequests;
using Branch.Domain.Inventory.InventoryQuarantines;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryDisposals;

/// <summary>
/// يمثل كمية أُتلفت فعلياً من سجل عزل ودفعة محددين، ويحفظ تكلفة الدفعة وقت التنفيذ.
/// </summary>
public sealed class InventoryDisposalLine : EntityBase
{
    private InventoryDisposalLine()
    {
    }

    public Guid InventoryBatchId { get; private set; }
    public Guid InventoryQuarantineId { get; private set; }
    public decimal DisposedQuantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }

    internal static InventoryDisposalLine Create(
        InventoryDisposalRequest request,
        InventoryDisposalLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.RequestLine);
        ArgumentNullException.ThrowIfNull(input.Quarantine);
        ArgumentNullException.ThrowIfNull(input.Batch);

        if (request.Lines.All(line => line.Id != input.RequestLine.Id))
            throw new InvalidOperationException("The disposal line must belong to the approved request.");

        if (input.RequestLine.InventoryQuarantineId != input.Quarantine.Id
            || input.RequestLine.InventoryBatchId != input.Batch.Id
            || input.Quarantine.InventoryBatchId != input.Batch.Id)
            throw new InvalidOperationException("The request line, quarantine and actual batch must reference the same inventory records.");

        if (input.Quarantine.Status != InventoryQuarantineStatus.DisposalRequested)
            throw new InvalidOperationException("The quarantine must be reserved for an approved disposal request.");

        if (input.ApprovedQuantity < 0 || input.ApprovedQuantity > input.RequestLine.RequestedQuantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Approved quantity must be between zero and the requested quantity.");

        if (input.DisposedQuantity <= 0 || input.DisposedQuantity > input.ApprovedQuantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Disposed quantity must be positive and cannot exceed the approved quantity.");

        if (input.DisposedQuantity > input.Quarantine.Quantity)
            throw new ArgumentOutOfRangeException(nameof(input), "Disposed quantity cannot exceed the original quarantined quantity.");

        return new InventoryDisposalLine
        {
            InventoryBatchId = input.Batch.Id,
            InventoryQuarantineId = input.Quarantine.Id,
            DisposedQuantity = input.DisposedQuantity,
            UnitCostSnapshot = input.Batch.UnitCost
        };
    }
}
