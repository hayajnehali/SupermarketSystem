namespace Branch.Domain.Inventory.InventoryMovements;

/// <summary>
/// يحدد نوع الحركة التي تسجل أثراً مخزنياً دائماً في دفتر الحركات؛ القيم رقمية ثابتة ومتوافقة مع المخطط الفيزيائي.
/// </summary>
public enum InventoryMovementType : byte
{
    Receipt = 1,
    SaleIssue = 2,
    SaleReturn = 3,
    LocationTransfer = 4,
    BranchTransferOut = 5,
    BranchTransferIn = 6,
    Quarantine = 7,
    Disposal = 8,
    StocktakeAdjustment = 9,
    ManualAdjustment = 10,
    Reversal = 11,
    QuarantineRelease = 12,
    OpeningStock = 13,
    ExcessReturn = 14
}
