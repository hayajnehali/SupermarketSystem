using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Stock;

/// <summary>
/// يختبر تكوين دفتر الحركات وربط كل خط بالدفعة ومواقعها الفعلية، والتحقق من متطلبات المواقع وعدم تعديل السجل التاريخي.
/// </summary>
public sealed class InventoryMovementTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static (InventoryBatch Batch, Warehouse Warehouse, WarehouseLocation Location) CreateInventory()
    {
        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        var locationId = warehouse.AddLocation("FLOOR", "Sales floor", WarehouseLocationType.SalesFloor, true);
        var location = warehouse.Locations.Single(x => x.Id == locationId);
        var batch = InventoryBatch.Create(Guid.NewGuid(), Guid.NewGuid(), warehouse.Id, Now, 10m, 1.25m, false);
        return (batch, warehouse, location);
    }

    private static InventoryMovement CreateReceipt()
    {
        var inventory = CreateInventory();
        return InventoryMovement.Create(
            "MOV-001",
            InventoryMovementType.Receipt,
            "PurchaseReceipt",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now,
            Now.AddMinutes(1),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 2m, DestinationLocation: inventory.Location)]);
    }

    [Fact]
    public void Create_ShouldGenerateMovementAndLineIdsAndDeriveProductUnitBatchAndCostFromActualBatch()
    {
        var inventory = CreateInventory();
        var movement = InventoryMovement.Create(
            "MOV-001",
            InventoryMovementType.Receipt,
            "PurchaseReceipt",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now,
            Now.AddMinutes(1),
            Guid.NewGuid(),
            Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 2m, DestinationLocation: inventory.Location)]);
        var line = Assert.Single(movement.Lines);

        Assert.NotEqual(Guid.Empty, movement.Id);
        Assert.NotEqual(Guid.Empty, line.Id);
        Assert.Equal(inventory.Batch.ProductId, line.ProductId);
        Assert.Equal(inventory.Batch.ProductUnitId, line.ProductUnitId);
        Assert.Equal(inventory.Batch.Id, line.InventoryBatchId);
        Assert.Equal(inventory.Batch.UnitCost, line.UnitCostSnapshot);
        Assert.Equal(2.5m, line.LineValue);
    }

    [Fact]
    public void Create_ShouldRejectLocationFromAnotherWarehouse()
    {
        var inventory = CreateInventory();
        var otherWarehouse = Warehouse.Create("OTHER", "Other warehouse");
        var otherLocationId = otherWarehouse.AddLocation(
            "FLOOR", "Sales floor", WarehouseLocationType.SalesFloor, true);
        var otherLocation = otherWarehouse.Locations.Single(x => x.Id == otherLocationId);

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-002", InventoryMovementType.Receipt, "Receipt", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, DestinationLocation: otherLocation)]));
    }

    [Fact]
    public void ReceiptWithoutDestination_ShouldThrow()
    {
        var inventory = CreateInventory();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-003", InventoryMovementType.Receipt, "Receipt", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m)]));
    }

    [Fact]
    public void Create_WithoutLines_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-004", InventoryMovementType.ManualAdjustment, "Adjustment", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(), []));
    }
}
