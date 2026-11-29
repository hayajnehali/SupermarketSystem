using Branch.Domain.Inventory.Stock;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stock;

/// <summary>
/// يختبر تكوين دفتر الحركات وخطوطه والتحقق من متطلبات المواقع وعدم تعديل السجل التاريخي.
/// </summary>
public sealed class InventoryMovementTests
{
    private static InventoryMovement CreateReceipt() =>
        InventoryMovement.Create(
            "MOV-001",
            InventoryMovementType.Receipt,
            "PurchaseReceipt",
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 29, 9, 1, 0, DateTimeKind.Utc),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [new InventoryMovementLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2m, 1.25m,
                DestinationLocationId: Guid.NewGuid())]);

    [Fact]
    public void Create_ShouldGenerateMovementAndLineIdsAndCalculateHistoricalValue()
    {
        var movement = CreateReceipt();
        var line = Assert.Single(movement.Lines);

        Assert.NotEqual(Guid.Empty, movement.Id);
        Assert.NotEqual(Guid.Empty, line.Id);
        Assert.Equal(2.5m, line.LineValue);
        Assert.Equal(1.25m, line.UnitCostSnapshot);
    }

    [Fact]
    public void ReceiptWithoutDestination_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-002", InventoryMovementType.Receipt, "Receipt", Guid.NewGuid(), Guid.NewGuid(),
            new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 29, 9, 0, 1, DateTimeKind.Utc),
            Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, 1m)]));
    }

    [Fact]
    public void Create_WithoutLines_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-003", InventoryMovementType.ManualAdjustment, "Adjustment", Guid.NewGuid(), Guid.NewGuid(),
            new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 29, 9, 0, 1, DateTimeKind.Utc),
            Guid.NewGuid(), Guid.NewGuid(), []));
    }
}
