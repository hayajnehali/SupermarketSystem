# TD-60 — Purchase Orders

**Status:** Owner-approved decision (2026-12-28); the backend is implemented
**Depends on:** TD-54, TD-55, TD-57 and TD-59
**Scope:** Creating, changing, approving, amending and cancelling purchase orders, through Central.Api. Sending the order to the branch is in TD-61. Branch requests, receiving, invoices and returns are separate slices.

## Requirements

| Requirement | Result |
|---|---|
| BRS-PUR-008, Central creates and approves orders | Done, with separate permissions |
| BRS-PUR-009, supplier, items, quantities, prices and terms | Done |
| BRS-PUR-010, status, date, creator and approver | Done; every approved revision is kept |
| BRS-PRD-006, no new transaction for a deactivated product | Done for orders; a draft product is refused too |
| Supplier decisions 32.1 and 32.2, only an approved supplier | Checked at creation, approval and amendment |
| BRS-PUR-006 and 007, branch requests | Need the synchronization slice; `PurchaseRequestId` stays empty |
| BRS-PUR-012 to 019, receiving | Done (TD-63) |
| BRS-PUR-011, receiving without an order | Later stage (TD-63) |

## Owner decisions

1. **Receiving branch.** An order has exactly one receiving branch. Two branches need two orders.
2. **Number.** The system numbers the orders by the year of the order date, for example `PO-2026-000001`.
3. **Price.** A line without a price takes the supplier's current price for the unit. The price can be changed until approval. Without a current price, the line needs one.
4. **Draft.** The details and all lines of a draft can be replaced. The supplier and the branch stay.
5. **Amendment.** An approved order can be amended until receiving starts. An amendment is approved at once, as a new revision.
6. **Cancellation.** A draft or an approved order that is not received yet can be cancelled. The actor, the time and a required reason are kept.
7. **Terms.** The order has optional free text for its terms.
8. **Products (2026-12-29).** Every ordered product must be active. A draft product is refused when lines are entered, at approval and in an amendment, also while the order itself is a draft.

A user with both permissions may approve an order that they created.

## API

| Endpoint | Permission `central.purchase-orders.` |
|---|---|
| `GET api/PurchaseOrders`, `{id}`, `{id}/revisions/{number}` | `view` |
| `POST api/PurchaseOrders`, `PUT {id}` | `create` |
| `POST {id}/approve`, `{id}/amend` | `approve` |
| `POST {id}/cancel` | `cancel` |

Run `sync-permissions` once after deployment to store the new permissions.

## Changes to the model

- New tables for orders, lines, revisions, revision lines and the yearly sequence. No migration and no package is added.
- `BranchId`, `Terms` and the cancellation fields are new. Lines, revisions and revision lines hold the identity of their owner, so EF Core needs no shadow foreign key.
- Lines are deleted when they are replaced (TD-55). Approved lines stay in their revision, with the supplier's product code.

## Implementation notes

- `PurchaseOrderSequence` is its own aggregate, one row for each year. Two orders created at the same moment take the same number, and the second save fails with a conflict, so numbers have no duplicates and no gaps. The user repeats the request.
- `GetReferencesAsync` reads the supplier status, the branch, the units, the current prices and the supplier's product codes in one query. A code recorded for the unit comes before one recorded for the whole product.
- Every change of a draft also changes the order row, so an edit conflicts with a parallel approval.
- `InputChecks` holds the input checks that suppliers, orders and prices share.
- A quantity cannot have more decimals than its unit allows (TD-61). The check runs when lines are entered, and an order keeps its lines if the unit changes later.
- Checked through the real API on a temporary database: 70 checks, including every rule above, the permissions, Arabic messages, three rounds of eight parallel orders and parallel approval with editing.

## Not covered

- Receiving without an order, and closing an order that never arrives completely (TD-63).
- User interface.
