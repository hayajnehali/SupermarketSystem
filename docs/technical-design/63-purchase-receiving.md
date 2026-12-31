# TD-63 — Purchase Receiving

**Status:** Owner-approved decisions (2026-12-29); the backend is implemented
**Depends on:** TD-05, TD-10, TD-60, TD-61 and TD-62
**Scope:** Stage 5 of TD-61: receiving goods in the branch against an approved purchase order, sending the receipt to Central, and the decision of Central on excess quantities.

## Requirements

| Requirement | Result |
|---|---|
| BRS-PUR-012 and 013, partial receiving, with ordered, received and outstanding quantities | Done, in the branch and in Central |
| BRS-PUR-014 and 015, excess apart and not for sale before approval | Done |
| BRS-PUR-016 to 018, own cost, batch, expiry, employee and references | Done |
| BRS-PUR-019, history of receipts and approvals | Done |
| BRS-PUR-011, receiving without an order | Later stage. Central can approve an order, and it reaches the branch within about a minute |

## Owner decisions

1. **Entering the stock.** What belongs to the order is for sale at once, also without internet. The excess enters the stock as unavailable and waits for Central. This replaces the earlier model, in which every line waited for Central.
2. **Refused excess** stays in the branch as unavailable stock. It leaves when an employee confirms that it was handed back to the supplier.
3. **Synchronization** uses the change number in both directions, without Outbox and Inbox tables. A receipt is a complete record that can be sent again, so nothing happens twice.
4. **Receiving without an order** is a later stage.

## Example

An order has 100 pieces, and 110 arrive.

| Step | On hand | For sale |
|---|---|---|
| The employee records 110 | 110 | 100 |
| Central approves 4 of the 10 | 110 | 104 |
| The employee returns 6 to the supplier | 104 | 104 |

## API

| Endpoint | Permission |
|---|---|
| Branch `GET api/PurchaseReceipts`, `{id}` | `branch.purchase-receipts.view` |
| Branch `POST api/PurchaseReceipts` | `branch.purchase-receipts.create` |
| Branch `POST api/PurchaseReceipts/{id}/return-excess` | `branch.purchase-receipts.return-excess` |
| Central `GET api/PurchaseReceipts`, `{id}` | `central.purchase-receipts.view` |
| Central `POST api/PurchaseReceipts/{id}/excess-decision` | `central.purchase-receipts.decide-excess` |
| Central `purchase-receipts` and `purchase-receipt-decision-changes` on `api/BranchSynchronization` | The branch key |

The unit cost in the branch needs `branch.stock.view-costs`. Run `sync-permissions` in Central after deployment.

## Rules

- **Each delivery is a new receipt.** An order line can appear more than once, for example with two expiry dates. Every line becomes its own batch.
- **Excess** is what is received above the outstanding quantity of the order line. A delivery after the order is complete is all excess.
- **Units.** Goods are received in the unit of the order. Stock is counted in the base unit, with the conversion that applies at that time, and the receipt keeps this conversion (BRS-PRD-019). Without a conversion the line is refused.
- **Cost.** The batch takes the price of the order, divided by the conversion and rounded to six decimals. The employee cannot change it. Differences belong to the supplier invoice (PUR-06).
- **The decision** covers every line with excess at once and is final. It can approve a part.
- **Status of the order** in Central follows the receipts: partially or fully received. After the first receipt the order can no longer be amended or cancelled.

## Order changed before the receipt arrived

Central can cancel or amend an order while the branch receives it without internet. The goods are in the branch all the same. Central therefore stores the receipt, marks it with `HasOrderConflict`, and does not change the order. When the change reaches the branch, further receiving for this order is refused.

## Integrity

- The receipt, the batches, the balances and the movement are saved in one commit.
- **Parallel receipts.** A receipt also changes the row of the order in the branch, so two parallel receipts cannot count the same outstanding quantity. One of them ends with a conflict.
- **Repeated requests** carry the same `OperationId`, as in TD-62.
- **Sending.** `BranchToCentralSync` moves forward only after Central confirmed the page. A lost answer sends the page again. Central recognizes a receipt by its identity.
- **Bad records.** Central refuses a receipt that does not match its order and stores the others. The branch keeps the reason in `SyncRejections`.

## Changes to the model

- **Central:** `BranchPurchaseReceipt` is new. `PurchaseReceiptReview` is now stored and keeps who decided and why. `PurchaseOrder.UpdateReceivingStatus` replaces `SetReceivingStatus`.
- **Branch:** `PurchaseReceipt` is created in one step. Its draft steps and the steps of a receipt without an order are removed, because no use case needs them now. The fields for a receipt without an order stay.
- The key from a batch to its receipt line no longer includes the unit, because the two units can differ.
- `ChangeFeed` and `RowVersions` moved to the shared Infrastructure project.

## Known limits

- An order that never arrives completely stays partially received. Central cannot close its rest yet.
- A receipt with a mistake cannot be corrected in the branch.
- Central sees that a receipt has a conflict, but has no action for it.
- Nobody is notified. The list in Central shows the receipts that wait for a decision.
- Central sees receipts, but not the stock of the branch.
- No migration and no user interface.
