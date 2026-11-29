using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Transfers;
using Branch.Domain.Inventory.Warehouses;
using Xunit;

namespace Branch.Domain.UnitTests.Inventory.Transfers;

/// <summary>
/// يختبر هوية كل قسط استلام مستقل وربطه بدفعة ذات كمية أصلية ثابتة وحركة واردة واحدة صحيحة.
/// </summary>
public sealed class StockTransferReceiptLineTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

    private static (StockTransferReceiptLine Receipt, InventoryBatch Batch, InventoryMovement Movement) CreateReceipt(
        decimal receiptQuantity = 4m,
        decimal batchQuantity = 4m,
        Guid? batchReceiptLineId = null,
        Guid? movementOperationId = null)
    {
        var transferId = Guid.NewGuid();
        var transferLineId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var operationId = Guid.NewGuid();
        var receipt = StockTransferReceiptLine.CreatePending(
            transferId, transferLineId, Guid.NewGuid(), receiptQuantity,
            actorId, Now, operationId);

        var warehouse = Warehouse.Create("MAIN", "Main warehouse");
        var locationId = warehouse.AddLocation(
            "BACK", "Backroom", WarehouseLocationType.Backroom, false);
        var location = warehouse.Locations.Single(x => x.Id == locationId);

        var batch = InventoryBatch.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            warehouse.Id,
            Now,
            batchQuantity,
            2.5m,
            false,
            sourceStockTransferLineId: transferLineId,
            sourceStockTransferReceiptLineId: batchReceiptLineId ?? receipt.Id);

        var movement = InventoryMovement.Create(
            "MOV-TR-001",
            InventoryMovementType.BranchTransferIn,
            nameof(StockTransferReceiptLine),
            receipt.Id,
            movementOperationId ?? operationId,
            Now,
            Now.AddSeconds(1),
            actorId,
            Guid.NewGuid(),
            [new InventoryMovementLineInput(batch, receiptQuantity, DestinationLocation: location)]);

        return (receipt, batch, movement);
    }

    [Fact]
    public void Complete_ShouldLinkOneInstallmentToItsOwnBatchAndMovementLine()
    {
        var (receipt, batch, movement) = CreateReceipt();
        var movementLine = Assert.Single(movement.Lines);

        receipt.Complete(batch, movement, movementLine);

        Assert.True(receipt.IsCompleted);
        Assert.Equal(batch.Id, receipt.InventoryBatchId);
        Assert.Equal(movement.Id, receipt.InventoryMovementId);
        Assert.Equal(movementLine.Id, receipt.InventoryMovementLineId);
        Assert.Equal(4m, batch.OriginalQuantity);
    }

    [Fact]
    public void Complete_ShouldRejectBatchLinkedToAnotherReceiptInstallment()
    {
        var (receipt, batch, movement) = CreateReceipt(batchReceiptLineId: Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            receipt.Complete(batch, movement, Assert.Single(movement.Lines)));
        Assert.False(receipt.IsCompleted);
    }

    [Fact]
    public void Complete_ShouldRejectBatchWithDifferentOriginalQuantity()
    {
        var (receipt, batch, movement) = CreateReceipt(receiptQuantity: 4m, batchQuantity: 5m);

        Assert.Throws<InvalidOperationException>(() =>
            receipt.Complete(batch, movement, Assert.Single(movement.Lines)));
    }

    [Fact]
    public void Complete_ShouldRejectMovementWithDifferentOperationIdentity()
    {
        var (receipt, batch, movement) = CreateReceipt(movementOperationId: Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            receipt.Complete(batch, movement, Assert.Single(movement.Lines)));
    }

    [Fact]
    public void Complete_ShouldRejectSecondCompletion()
    {
        var (receipt, batch, movement) = CreateReceipt();
        var movementLine = Assert.Single(movement.Lines);

        receipt.Complete(batch, movement, movementLine);

        Assert.Throws<InvalidOperationException>(() =>
            receipt.Complete(batch, movement, movementLine));
    }
}
