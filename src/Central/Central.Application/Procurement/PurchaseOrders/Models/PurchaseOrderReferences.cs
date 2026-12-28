namespace Central.Application.Procurement.PurchaseOrders.Models;

/// <summary>What the database knows about the supplier, branch and units of an order.</summary>
public sealed record PurchaseOrderReferences(
    bool SupplierIsApproved, bool BranchIsActive, IReadOnlyList<PurchasableUnit> Units);
