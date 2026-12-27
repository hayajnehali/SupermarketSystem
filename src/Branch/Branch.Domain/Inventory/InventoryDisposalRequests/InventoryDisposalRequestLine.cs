using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Inventory.InventoryDisposalRequests;

/// <summary>
/// يمثل كمية مطلوبة للإتلاف من سجل عزل ودفعة محددين، ولا يملك دورة حياة مستقلة عن طلب الإتلاف.
/// </summary>
public sealed class InventoryDisposalRequestLine : EntityBase
{
    private InventoryDisposalRequestLine()
    {
    }

    public Guid InventoryQuarantineId { get; private set; }
    public Guid InventoryBatchId { get; private set; }
    public decimal RequestedQuantity { get; private set; }

    internal static InventoryDisposalRequestLine Create(InventoryDisposalRequestLineInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.InventoryQuarantineId == Guid.Empty || input.InventoryBatchId == Guid.Empty)
            throw new ArgumentException("Quarantine and batch identifiers are required.", nameof(input));
        if (input.RequestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Requested disposal quantity must be positive.");

        return new InventoryDisposalRequestLine
        {
            InventoryQuarantineId = input.InventoryQuarantineId,
            InventoryBatchId = input.InventoryBatchId,
            RequestedQuantity = input.RequestedQuantity
        };
    }
}
