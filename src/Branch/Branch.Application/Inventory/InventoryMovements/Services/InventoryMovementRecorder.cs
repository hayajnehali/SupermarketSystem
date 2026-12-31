using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Domain.Inventory.InventoryMovements;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Inventory.InventoryMovements.Services;

/// <summary>
/// يضيف سجل الحركة لكل عملية تغيّر المخزون، مع الموظف والجهاز والوقت؛ تحفظه حالة الاستخدام مع الأرصدة في المعاملة نفسها.
/// </summary>
public sealed class InventoryMovementRecorder(IInventoryMovementRepository movements, ICurrentActor actor, IClock clock)
{
    /// <param name="type">What the movement does to the stock.</param>
    /// <param name="sourceType">One of InventorySources.</param>
    /// <param name="sourceId">The record that caused the movement.</param>
    /// <param name="operationId">The same for every repetition of one operation; a second movement with it cannot be saved.</param>
    /// <param name="lines">The batches, quantities and locations.</param>
    /// <param name="reason">Why the employee did it, in free text.</param>
    public void RecordMovement(InventoryMovementType type, string sourceType, Guid sourceId, Guid operationId,
        IEnumerable<InventoryMovementLineInput> lines, string? reason = null)
    {
        var now = clock.UtcNow.UtcDateTime;
        movements.Add(InventoryMovement.Create(
            GenerateMovementNumber(now), type, sourceType, sourceId, operationId, now, now, actor.RequireEmployeeId(), operationId, lines,
            Guid.TryParse(actor.DeviceId, out var deviceId) ? deviceId : null, reasonDescription: reason));
    }

    // Not a sequence: parallel sales would wait for each other or fail on the same next number.
    private static string GenerateMovementNumber(DateTime now) => $"IM-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
}
