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


    [Fact]
    public void SaleReturn_ShouldRequireOnlyDestinationLocation()
    {
        var inventory = CreateInventory();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-005", InventoryMovementType.SaleReturn, "SaleReturn", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m)]));

        var movement = InventoryMovement.Create(
            "MOV-006", InventoryMovementType.SaleReturn, "SaleReturn", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, DestinationLocation: inventory.Location)]);

        Assert.Single(movement.Lines);
    }

    [Fact]
    public void QuarantineAndRelease_ShouldRequireTheSamePhysicalLocation()
    {
        var inventory = CreateInventory();

        var quarantine = InventoryMovement.Create(
            "MOV-007", InventoryMovementType.Quarantine, "Quarantine", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(
                inventory.Batch, 1m, inventory.Location, inventory.Location)]);

        var release = InventoryMovement.Create(
            "MOV-008", InventoryMovementType.QuarantineRelease, "QuarantineRelease", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(
                inventory.Batch, 1m, inventory.Location, inventory.Location)]);

        Assert.Single(quarantine.Lines);
        Assert.Single(release.Lines);
    }

    [Fact]
    public void Quarantine_ShouldRejectDifferentSourceAndDestinationLocations()
    {
        var inventory = CreateInventory();
        var otherLocationId = inventory.Warehouse.AddLocation(
            "BACK", "Backroom", WarehouseLocationType.Backroom, false);
        var otherLocation = inventory.Warehouse.Locations.Single(x => x.Id == otherLocationId);

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-009", InventoryMovementType.Quarantine, "Quarantine", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, inventory.Location, otherLocation)]));
    }

    [Fact]
    public void StocktakeAdjustment_ShouldRequireApprovedAllocationIdentity()
    {
        var inventory = CreateInventory();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-010", InventoryMovementType.StocktakeAdjustment, "StocktakeVariance", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, DestinationLocation: inventory.Location)]));

        var allocationId = Guid.NewGuid();
        var movement = InventoryMovement.Create(
            "MOV-011", InventoryMovementType.StocktakeAdjustment, "StocktakeVariance", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(
                inventory.Batch, 1m, DestinationLocation: inventory.Location,
                SourceStocktakeVarianceDecisionAllocationId: allocationId)]);

        Assert.Equal(allocationId, Assert.Single(movement.Lines).SourceStocktakeVarianceDecisionAllocationId);
    }

    [Fact]
    public void ManualAdjustment_ShouldRequireExactlyOneLocation()
    {
        var inventory = CreateInventory();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-012", InventoryMovementType.ManualAdjustment, "ManualAdjustment", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(
                inventory.Batch, 1m, inventory.Location, inventory.Location)]));

        var increase = InventoryMovement.Create(
            "MOV-013", InventoryMovementType.ManualAdjustment, "ManualAdjustment", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, DestinationLocation: inventory.Location)]);

        Assert.Single(increase.Lines);
    }

    [Fact]
    public void LocationTransfer_ShouldRejectSameLocation()
    {
        var inventory = CreateInventory();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-014", InventoryMovementType.LocationTransfer, "LocationTransfer", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, inventory.Location, inventory.Location)]));
    }

    [Fact]
    public void Reversal_ShouldRequireOriginalMovementAndRejectReferenceOnOtherTypes()
    {
        var inventory = CreateInventory();
        var reversalId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-015", InventoryMovementType.Reversal, "Reversal", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, SourceLocation: inventory.Location)]));

        var reversal = InventoryMovement.Create(
            "MOV-016", InventoryMovementType.Reversal, "Reversal", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, SourceLocation: inventory.Location)],
            reversesInventoryMovementId: reversalId);

        Assert.Equal(reversalId, reversal.ReversesInventoryMovementId);

        Assert.Throws<ArgumentException>(() => InventoryMovement.Create(
            "MOV-017", InventoryMovementType.Receipt, "Receipt", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(inventory.Batch, 1m, DestinationLocation: inventory.Location)],
            reversesInventoryMovementId: reversalId));
    }

    [Fact]
    public void StocktakeAdjustment_ShouldRejectBatchWithDifferentAllocationProvenance()
    {
        var inventory = CreateInventory();
        var lineAllocationId = Guid.NewGuid();
        var batchAllocationId = Guid.NewGuid();

        var adjustmentBatch = InventoryBatch.Create(
            inventory.Batch.ProductId,
            inventory.Batch.ProductUnitId,
            inventory.Batch.WarehouseId,
            Now,
            1m,
            inventory.Batch.UnitCost,
            false,
            sourceStocktakeVarianceDecisionAllocationId: batchAllocationId);

        Assert.Throws<InvalidOperationException>(() => InventoryMovement.Create(
            "MOV-018", InventoryMovementType.StocktakeAdjustment, "StocktakeVariance", Guid.NewGuid(), Guid.NewGuid(),
            Now, Now.AddSeconds(1), Guid.NewGuid(), Guid.NewGuid(),
            [new InventoryMovementLineInput(
                adjustmentBatch, 1m, DestinationLocation: inventory.Location,
                SourceStocktakeVarianceDecisionAllocationId: lineAllocationId)]));
    }

}
